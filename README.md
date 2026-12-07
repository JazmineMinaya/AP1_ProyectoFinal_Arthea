# Arthea

> Cada expresión, una historia. Cada historia, arte.

## Descripción del proyecto

Arthea es una plataforma web de comercio artístico desarrollada con el propósito de conectar artistas con clientes interesados en adquirir obras de arte y contratar servicios artísticos.

El sistema surge de la necesidad de proporcionar a los artistas un espacio digital donde puedan exhibir sus creaciones, gestionar sus portafolios, comercializar sus obras y ofrecer sus servicios, facilitando al cliente el descubrimiento de nuevos talentos y el acceso a una experiencia de compra organizada, segura y transparente.

Arthea integra los procesos de gestión artística, comercial, administrativa y financiera dentro de una misma plataforma.

## Integrantes

| Estudiante | Matrícula |
|---|---|
| Julymar Santos Balbi | 1000-5890 |
| Jazmine Arleny Minaya Peralta | 1000-6143 |

## Credenciales de acceso

### Administradores

| Correo electrónico | Contraseña |
|---|---|
| administradoradmin@ucne.edu.do | `A@123456a` |
| julymarsantos@ucne.edu.do | `JA@123456j` |
| jazmineminaya21@ucne.edu.do | `J@123456j` |

### Artistas

| Correo electrónico | Contraseña |
|---|---|
| gabrielduarte@gmail.com | `G@123456g` |
| melodysantos@gmail.com | `M@123456m` |
| valentinacastillo@gmail.com | `V@123456v` |

### Cliente

| Correo electrónico | Contraseña |
|---|---|
| celestebautista@gmail.com | `C@123456c` |
| melanie20@gmail.com | `M@123456m` |

## Mini manual de usuario

### 1. Acceso al sistema

El visitante puede explorar el catálogo artístico sin necesidad de iniciar sesión.

Para acceder a las funcionalidades comerciales, deberá iniciar sesión o registrarse como cliente o artista. El sistema identifica el rol del usuario autenticado y habilita las funcionalidades correspondientes.

### 2. Módulo del cliente

El cliente puede:

- Explorar el catálogo de obras, servicios y portafolios.
- Consultar información de los artistas.
- Buscar y filtrar contenido artístico.
- Agregar obras y servicios al carrito de compras.
- Especificar los requerimientos de los servicios contratados.
- Adjuntar imágenes y enlaces de referencia.
- Confirmar pedidos y realizar pagos simulados.
- Consultar el estado de sus pedidos.
- Confirmar la recepción de obras y servicios.
- Consultar su historial de transacciones y comprobantes.
- Realizar valoraciones.
- Solicitar reembolsos.
- Recibir notificaciones en tiempo real.

### 3. Módulo del artista

El artista puede:

- Gestionar sus obras artísticas.
- Registrar y administrar sus servicios.
- Crear portafolios para exhibir sus trabajos.
- Establecer precios y disponibilidad.
- Aprobar o rechazar solicitudes de contratación.
- Gestionar la entrega de obras y servicios.
- Consultar su historial de ventas.
- Visualizar comisiones, ganancias y cargos por reembolsos.
- Consultar reportes de rendimiento comercial.
- Recibir notificaciones en tiempo real.

### 4. Módulo del administrador

El administrador es responsable de la supervisión general de la plataforma.

Entre sus funcionalidades se encuentran:

- Gestión de administradores, artistas y clientes.
- Gestión de obras, servicios y portafolios.
- Supervisión de solicitudes y pedidos.
- Consulta del historial general de transacciones.
- Evaluación y ejecución de solicitudes de reembolso.
- Consulta de reportes económicos y estadísticos.
- Supervisión de las operaciones comerciales.

## Flujo comercial del sistema

### Compra de obras artísticas

1. El cliente selecciona una obra disponible en el catálogo.
2. Agrega la obra al carrito de compras.
3. Confirma el pedido.
4. Realiza el pago simulado.
5. El sistema actualiza las existencias y genera el comprobante correspondiente.
6. El artista gestiona la entrega.
7. El cliente confirma la recepción.

### Contratación de servicios artísticos

1. El cliente selecciona un servicio del catálogo.
2. Completa los requerimientos de contratación.
3. Especifica la modalidad de entrega y proporciona las referencias necesarias.
4. Confirma la solicitud desde el carrito.
5. El artista evalúa los requerimientos y aprueba o rechaza la solicitud.
6. Una vez aprobada, el cliente puede realizar el pago.
7. El artista desarrolla y entrega el servicio.
8. El cliente confirma su recepción y puede realizar una valoración.

### Solicitud de reembolso

1. El cliente selecciona un artículo elegible para reembolso.
2. Indica el motivo de la solicitud.
3. Adjunta las evidencias correspondientes cuando sean requeridas.
4. El administrador evalúa la solicitud.
5. Si es aprobada, se ejecuta el reembolso dentro del sistema.
6. Se actualizan los registros económicos y se notifica a las partes involucradas.

## Reglas de negocio

| Concepto | Regla |
|---|---|
| Comisión de Arthea | 10 % del importe de la venta. |
| Ganancia del artista | 90 % del importe de la venta, antes de posibles reembolsos. |
| Aprobación de servicios | Plazo de 24 horas. |
| Compra de obras | No requiere aprobación previa del artista. |
| Contratación de servicios | Requiere aprobación del artista antes del pago. |
| Plazo de reembolso | Siete días laborables posteriores a la fecha de llegada establecida. |
| Porcentaje de reembolso | 50 % del subtotal del artículo aprobado. |
| Valoraciones | Escala de una a cinco estrellas. |

## Pruebas unitarias

El proyecto incorpora pruebas unitarias destinadas a verificar el comportamiento de los servicios, las validaciones y las reglas de negocio.

Para ejecutar las pruebas desde el directorio de la solución:

```bash
dotnet test
```

## Ejecución local

### Requisitos

- SDK de .NET 11.
- SQL Server.
- Visual Studio o un entorno de desarrollo compatible.
- Git.

### Instalación

Clonar el repositorio:

```bash
git clone https://github.com/JazmineMinaya/AP1_ProyectoFinal_Arthea.git
```

Restaurar las dependencias:

```bash
dotnet restore
```

Configurar la cadena de conexión de SQL Server correspondiente al entorno local.

Aplicar las migraciones de Entity Framework Core utilizando el proyecto Data y el proyecto web como proyecto de inicio.

Ejecutar la aplicación web:

```bash
dotnet run --project AP1_ProyectoFinal_Arthea
```
