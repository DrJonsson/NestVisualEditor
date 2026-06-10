using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using NestVisualEditor;
using NestVisualEditor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<NestGenService>();
builder.Services.AddScoped<StructureWorkspaceService>();
builder.Services.AddScoped<DiagramAdapterService>();
builder.Services.AddScoped<DragDropStoreService>();

await builder.Build().RunAsync();
