namespace Practice3.Api.Import.RabbitMq;

// The "Queue" section: which queue carries the run ids, and where RabbitMQ is.
public class QueueOptions
{
    public const string Section = "Queue";

    // "InMemory" (default: tests, a quick local run) or "RabbitMq".
    public string Provider { get; set; } = "InMemory";
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string QueueName { get; set; } = "practice3-imports";
}