namespace SimpleChat.Configuration;

public class StartInfoConfigurationProvider : ConfigurationProvider
{
    public override void Load()
    {
        Data = new Dictionary<string, string?>
        {
            ["Runtime:StartedAt"] = DateTime.UtcNow.ToString("O"),
            ["Runtime:Machine"] = Environment.MachineName
        };
    }
}

public class StartInfoConfigurationSource : IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new StartInfoConfigurationProvider();
}

public static class StartInfoExtensions
{
    public static IConfigurationBuilder AddStartInfo(this IConfigurationBuilder builder) =>
        builder.Add(new StartInfoConfigurationSource());
}