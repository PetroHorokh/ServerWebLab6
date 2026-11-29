var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

(string Name, string Title)[] services =
[
    ("identity", "Identity service (account, users)"),
    ("movies", "Movies service"),
    ("actors", "Actors service"),
    ("cast", "Cast service (movie actors)"),
    ("chat", "Chat service"),
];

app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "Cinema 101 API gateway";
    foreach (var (name, title) in services)
    {
        options.SwaggerEndpoint($"/swagger/{name}/v1/swagger.json", title);
    }

    options.EnablePersistAuthorization();
});

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapReverseProxy();

app.Run();
