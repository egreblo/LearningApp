using System.Net.Http.Json;
using Curiosity;
using Curiosity.Data.Firebase;
using Curiosity.Data.Mock;
using Curiosity.Domain;
using Curiosity.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(TimeProvider.System);

// Firebase konfiguracija je javna; ako je prazna, aplikacija radi u demo načinu s mock podacima.
var firebase = await LoadFirebaseConfigAsync(builder.HostEnvironment.BaseAddress);

if (firebase.IsConfigured)
{
    builder.Services.AddSingleton(firebase);
    builder.Services.AddSingleton<FirebaseBridge>();
    builder.Services.AddSingleton<IAuthService, FirebaseAuthService>();
    builder.Services.AddSingleton<IThreadRepository, FirebaseThreadRepository>();
    builder.Services.AddSingleton<ILlmProvider, FirebaseLlmProvider>();
}
else
{
    builder.Services.AddSingleton<IAuthService, MockAuthService>();
    builder.Services.AddSingleton<IThreadRepository, InMemoryThreadRepository>();
    builder.Services.AddSingleton<ILlmProvider, MockLlmProvider>();
}

builder.Services.AddScoped<QuestionService>();
builder.Services.AddScoped<ProfileService>();

await builder.Build().RunAsync();

static async Task<FirebaseConfig> LoadFirebaseConfigAsync(string baseAddress)
{
    try
    {
        using var http = new HttpClient { BaseAddress = new Uri(baseAddress) };
        return await http.GetFromJsonAsync<FirebaseConfig>("firebase-config.json") ?? new FirebaseConfig();
    }
    catch (Exception)
    {
        return new FirebaseConfig(); // nema datoteke ili nije valjan JSON: demo način
    }
}
