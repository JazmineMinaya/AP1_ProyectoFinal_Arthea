using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AP1_ProyectoFinal_Arthea.Hubs;

[Authorize(AuthenticationSchemes = "Notificaciones")]
public class NotificacionesHub : Hub
{
}
