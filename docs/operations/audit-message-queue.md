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
- `AuditOutboxMessageDispatchWorker` 持续消费并记录分发日志

## 配置项

`AuditMessageQueue` 配置节：

- `Provider`：`Memory` 或 `RabbitMQ`
- `RabbitMqConnectionString`：RabbitMQ 连接串
- `RabbitMqExchange`：交换机名称
- `RabbitMqRoutingKey`：路由键
- `PublishRetryCount`：发布失败重试次数
- `InitialRetryDelayMilliseconds`：初始重试间隔（毫秒，指数退避）
- `EnableDeadLetter`：是否启用死信投递
- `RabbitMqDeadLetterExchange`：死信交换机名称
- `RabbitMqDeadLetterRoutingKey`：死信路由键

## 运行方式

- 默认无需额外配置即可运行内存闭环
- 当 `Provider=RabbitMQ` 时，需配置有效连接串/交换机/路由键
- RabbitMQ 连续失败达到重试阈值后，消息将按配置投递到死信交换机
