# Outbox 消息队列最小闭环说明

## 目标

- 打通 Outbox 处理完成后的队列发布链路
- 保持可切换的消息队列发布器抽象
- 默认使用内存队列保证本地与测试可运行

## 当前实现

- `AuditOutboxProcessor` 在处理成功后发布 `AuditOutboxMessage`
- `SwitchableAuditOutboxMessagePublisher` 按配置选择发布器
- 默认 `Memory` 提供器使用 `InMemoryAuditOutboxMessageQueue`
- 已提供 `RabbitMqAuditOutboxMessagePublisher` 的真实发布、重试与死信投递
- 已提供 RabbitMQ 发布指标计数（成功、重试、失败、死信成功、死信失败）
- `AuditOutboxMessageDispatchWorker` 持续消费并记录分发日志

## 配置项

`AuditMessageQueue` 配置节：

- `Provider`：`Memory` 或 `RabbitMQ`
- `RabbitMqConnectionString`：RabbitMQ 连接串
- `RabbitMqExchange`：交换机名称
- `RabbitMqRoutingKey`：路由键
- `RabbitMqQueue`：主队列名称
- `RabbitMqConfirmTimeoutMilliseconds`：发布确认超时（毫秒）
- `PublishRetryCount`：发布失败重试次数
- `InitialRetryDelayMilliseconds`：初始重试间隔（毫秒，指数退避）
- `EnableDeadLetter`：是否启用死信投递
- `RabbitMqDeadLetterExchange`：死信交换机名称
- `RabbitMqDeadLetterRoutingKey`：死信路由键
- `RabbitMqDeadLetterQueue`：死信队列名称

## 运行方式

- 默认无需额外配置即可运行内存闭环
- 当 `Provider=RabbitMQ` 时，需配置有效连接串/交换机/路由键
- RabbitMQ 发布前会自动声明交换机与队列绑定，并启用发布确认
- RabbitMQ 连续失败达到重试阈值后，消息将按配置投递到死信交换机
- 就绪探针包含 `rabbitmq_publisher` 健康检查项
