using AP1_ProyectoFinal_Arthea.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AP1_ProyectoFinal_Arthea.Hubs;

[Authorize]
public class NotificacionesHub : Hub
{
}

public class NotificacionesTiempoReal(
    IHubContext<NotificacionesHub> hubContext) : INotificacionesTiempoReal
{
    public async Task Enviar(string usuarioId)
    {
        await hubContext.Clients.User(usuarioId)
            .SendAsync("RecibirNotificacion");
    }
}
