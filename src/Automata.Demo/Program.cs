using System.Globalization;

using Automata.Demo;
using Automata.Analyzer.Properties;

using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// The demo runs on the same analyzer assembly as the console and the window.
// Russian is the neutral culture of the message resources; the workbench
// switches Resources.Culture explicitly so the browser language never
// depends on the host locale.
Resources.Culture = new CultureInfo("en");

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

await builder.Build().RunAsync();
