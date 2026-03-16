using Insight.Application.Core.Interfaces;
using Insight.Application.Core.Services;
using Insight.Application.Core.Validation.Interfaces;
using Insight.Shared.Events.Implementations;
using Insight.Shared.Events.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Insight.Application.Core.DependencyInjection;

/// <summary>
/// 应用服务注册扩展类，集中配置命令、查询与事件相关服务。
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 添加应用层服务与处理器注册。
    /// </summary>
    /// <param name="services">依赖注入服务集合</param>
    /// <param name="assemblies">扫描处理器的程序集</param>
    /// <returns>服务集合实例</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, params Assembly[] assemblies)
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddTransient<ICommandBus, CommandBus>();
        services.AddTransient<IQueryBus, QueryBus>();
        services.AddTransient<IEventPublisher, EventPublisher>();
        services.AddTransient<IPipelineDispatcher, PipelineDispatcher>();
        services.AddTransient<IModulePermissionScanner, ModulePermissionScanner>();
        services.AddTransient<IModulePermissionRegistry, ModulePermissionRegistry>();

        RegisterHandlers(services, assemblies);
        return services;
    }

    /// <summary>
    /// 注册命令、查询与事件处理器实现。
    /// </summary>
    /// <param name="services">依赖注入服务集合</param>
    /// <param name="assemblies">扫描处理器的程序集</param>
    private static void RegisterHandlers(IServiceCollection services, Assembly[] assemblies)
    {
        var targetAssemblies = assemblies?.Length > 0 ? assemblies : new[] { Assembly.GetExecutingAssembly() };
        var handlerDefinitions = new HashSet<Type>
        {
            typeof(ICommandHandler<,>),
            typeof(ICommandHandlerVoid<>),
            typeof(IQueryHandler<,>),
            typeof(IEventHandler<>),
            typeof(IValidator<>)
        };

        foreach (var type in targetAssemblies.SelectMany(a => a.DefinedTypes))
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
            {
                continue;
            }

            foreach (var implementedInterface in type.ImplementedInterfaces)
            {
                if (!implementedInterface.IsGenericType)
                {
                    continue;
                }

                var definition = implementedInterface.GetGenericTypeDefinition();
                if (handlerDefinitions.Contains(definition))
                {
                    services.AddTransient(implementedInterface, type.AsType());
                }
            }
        }
    }
}



