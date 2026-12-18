using Curiosity;
using Curiosity.Data.Mock;
using Curiosity.Domain;
using Curiosity.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(TimeProvider.System);

// Mock implementacije: zamijeniti Supabase i Edge Function implementacijama
// (IThreadRepository, IAuthService, ILlmProvider); servisi i ekrani se ne mijenjaju.
builder.Services.AddSingleton<IThreadRepository, InMemoryThreadRepository>();
builder.Services.AddSingleton<IAuthService, MockAuthService>();
builder.Services.AddSingleton<ILlmProvider, MockLlmProvider>();

builder.Services.AddScoped<QuestionService>();
builder.Services.AddScoped<ProfileService>();

await builder.Build().RunAsync();
