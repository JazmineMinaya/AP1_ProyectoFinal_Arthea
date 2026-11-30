using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AP1_ProyectoFinal_Arthea.Hubs;

[Authorize]
public class NotificacionesHub : Hub
{
}
