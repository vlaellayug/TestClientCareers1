using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Ph.SignalR.Hubs;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace Ph.SignalR
{
    public sealed class HubComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            // Server Variables

            builder.AddNotificationHandler<ServerVariablesParsingNotification, HubServerVariablesHandler>();

            // SignalR Hubs

            builder.Services.AddSingleton<HubRoutes>();
            builder.Services.AddSignalR();
            builder.Services.AddPhSignalR();
        }
    }

    public static class Extensions
    {
        public static IServiceCollection AddPhSignalR(this IServiceCollection services)
        {
            services.Configure<UmbracoPipelineOptions>(options =>
            {
                options.AddFilter(new UmbracoPipelineFilter("phSignalR")
                {
                    Endpoints = app => app.UseEndpoints(endpoints =>
                    {
                        var hubRoutes = app.ApplicationServices.GetRequiredService<HubRoutes>();
                        hubRoutes.CreateRoutes(endpoints);
                    })
                });
            });

            return services;
        }
    }
}
