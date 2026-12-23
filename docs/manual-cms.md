---
title: "Manual del proyecto CMS"
subtitle: "Sistema Gestor de Contenido en ASP.NET Core MVC (.NET 10)"
author: "Sergio Serrano Vargas"
date: "Versión 0.19 · 19 de diciembre de 2026"
lang: es
---

# 1. Visión general

## 1.1 Objetivo

Construir un sistema gestor de contenidos (CMS) que permita administrar un **sitio web público**, una **intranet** y, en el futuro, **sistemas institucionales**. Es un proyecto de aprendizaje: cada decisión técnica se explica en este manual para que sirva como referencia.

## 1.2 Tecnologías

| Área | Tecnología | Para qué se usa |
|---|---|---|
| Framework | ASP.NET Core MVC (.NET 10) | Aplicación web y panel de administración |
| Base de datos | SQL Server | Almacenamiento; toda la lógica de datos en procedimientos almacenados |
| Acceso a datos | Dapper | Micro-ORM para ejecutar procedimientos y mapear resultados |
| Transacciones | Patrón Unit of Work | Agrupar varias operaciones en una sola transacción |
| Validación | FluentValidation | Reglas de validación de los DTOs, fuera de los controladores |
| Mapeo | Mapster | Convertir entidades en DTOs y viceversa |
| Seguridad | ASP.NET Core Identity | Login, usuarios y roles (con almacenes propios sobre Dapper) |
| Interfaz | AdminLTE | Plantilla del panel de administración |
| Tablas | DataTables | Listados con búsqueda, orden y paginación del lado del servidor |
| Mensajes | SweetAlert2 | Confirmaciones y notificaciones |
| Pruebas | xUnit + Moq | Pruebas unitarias |

## 1.3 Plan de trabajo

1. **Base de la solución y de los datos.** Solución con las cinco capas, Dapper, Unit of Work, scripts SQL versionados y layout AdminLTE.
2. **Seguridad.** ASP.NET Identity con almacenes propios en Dapper, login, usuarios y roles. Será el primer CRUD completo y el patrón para el resto (FluentValidation, Mapster, DataTables y SweetAlert2).
3. **Núcleo del CMS.** Sitios (web e intranet), categorías, páginas, artículos con estados, biblioteca multimedia y menús.
4. **Sitio público e intranet.** Rutas amigables, menús dinámicos e intranet con acceso autenticado.

Los sistemas institucionales quedan para una fase posterior.

## 1.4 Forma de trabajo

- Sergio escribe todo el código siguiendo las instrucciones de este manual.
- Cada parte se sube al repositorio `github.com/ssergiocr01/CMS` con un commit descriptivo y se revisa antes de continuar.
- Este manual crece con cada paso.

# 2. Arquitectura en capas

## 2.1 Las capas

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `CMS.Domain` | Entidades y reglas del negocio | Nadie |
| `CMS.Application` | Casos de uso, DTOs, interfaces (`IUnitOfWork`, repositorios), validadores y mapeos | Domain |
| `CMS.Infrastructure` | Implementación de las interfaces con Dapper y SQL Server | Application, Domain |
| `CMS.Web` | Controladores, vistas, AdminLTE y registro de dependencias | Application, Infrastructure |
| `CMS.Tests` | Pruebas unitarias | Domain, Application |

## 2.2 La regla de dependencias

Las dependencias siempre apuntan **hacia adentro**, hacia el dominio:

```
        CMS.Web
           │
           ▼
   CMS.Infrastructure ──► CMS.Application ──► CMS.Domain
```

- El dominio no sabe que existe una base de datos ni una página web.
- Application define **qué** se necesita mediante interfaces, por ejemplo `IUnitOfWork`.
- Infrastructure define **cómo** se hace: con Dapper, SQL Server y procedimientos almacenados.
- Web solo referencia Infrastructure para registrar las implementaciones en el contenedor de dependencias (`Program.cs`). Los controladores trabajan con los servicios de Application.

Gracias a esto se puede cambiar la forma de guardar datos sin tocar la lógica del negocio, y probar Application sin base de datos usando objetos simulados (Moq).

# 3. Paso 1: base de la solución

## 3.1 Crear la solución y los proyectos

Desde la carpeta del repositorio clonado:

```bash
dotnet new gitignore
dotnet new sln -n CMS

dotnet new classlib -n CMS.Domain -o src/CMS.Domain
dotnet new classlib -n CMS.Application -o src/CMS.Application
dotnet new classlib -n CMS.Infrastructure -o src/CMS.Infrastructure
dotnet new mvc -n CMS.Web -o src/CMS.Web
dotnet new xunit -n CMS.Tests -o tests/CMS.Tests

dotnet sln add src/CMS.Domain src/CMS.Application src/CMS.Infrastructure src/CMS.Web tests/CMS.Tests
```

Qué hace cada comando:

- `dotnet new gitignore` crea un `.gitignore` estándar de .NET para no subir `bin/` ni `obj/`.
- `dotnet new sln` crea el archivo de solución que agrupa los proyectos. En .NET 10 se genera `CMS.slnx`, el nuevo formato XML de solución, más simple que el `.sln` clásico; Visual Studio 2026 lo abre directamente.
- `classlib` crea bibliotecas de clases; `mvc` crea la aplicación web; `xunit`, el proyecto de pruebas.
- Las carpetas `src/` y `tests/` separan el código de producción de las pruebas.

## 3.2 Referencias entre proyectos

```bash
dotnet add src/CMS.Application reference src/CMS.Domain
dotnet add src/CMS.Infrastructure reference src/CMS.Application src/CMS.Domain
dotnet add src/CMS.Web reference src/CMS.Application src/CMS.Infrastructure
dotnet add tests/CMS.Tests reference src/CMS.Domain src/CMS.Application
```

Estas referencias aplican la regla de dependencias de la sección 2.2. Si alguna vez una capa interna necesitara referenciar una externa (por ejemplo, Domain a Infrastructure), es señal de que algo está mal diseñado.

## 3.3 Paquetes NuGet

```bash
dotnet add src/CMS.Application package FluentValidation
dotnet add src/CMS.Application package Mapster
dotnet add src/CMS.Infrastructure package Dapper
dotnet add src/CMS.Infrastructure package Microsoft.Data.SqlClient
dotnet add src/CMS.Application package FluentValidation.DependencyInjectionExtensions
dotnet add tests/CMS.Tests package Moq
```

| Paquete | Proyecto | Motivo |
|---|---|---|
| FluentValidation | Application | Los validadores viven junto a los DTOs que validan |
| Mapster | Application | Los mapeos entidad ↔ DTO son parte de los casos de uso |
| Dapper | Infrastructure | Solo la capa de datos habla con la base de datos |
| Microsoft.Data.SqlClient | Infrastructure | Proveedor actual de conexión a SQL Server |
| FluentValidation.DependencyInjectionExtensions | Application | Registrar los validadores en el contenedor (ver 3.8) |
| Moq | Tests | Simular interfaces en las pruebas |

## 3.4 Estructura esperada

```
CMS/
├── .gitignore
├── CMS.slnx
├── src/
│   ├── CMS.Domain/
│   ├── CMS.Application/
│   ├── CMS.Infrastructure/
│   └── CMS.Web/
└── tests/
    └── CMS.Tests/
```

## 3.5 Limpieza, verificación y commit

1. Borrar los archivos `Class1.cs` de `CMS.Domain`, `CMS.Application` y `CMS.Infrastructure`.
2. Compilar: `dotnet build`. Debe terminar sin errores.
3. Opcional: abrir `CMS.slnx` en Visual Studio para ver la solución completa.
4. Subir los cambios desde Visual Studio (ver 3.7).


## 3.6 Advertencia NU1903 en Microsoft.Bcl.Cryptography

Al compilar puede aparecer esta advertencia en `CMS.Infrastructure` y `CMS.Web`:

> NU1903: El paquete "Microsoft.Bcl.Cryptography" 10.0.15 tiene una vulnerabilidad de gravedad alta conocida (GHSA-jhxf-6qff-p2jg).

**Causa.** No instalamos ese paquete directamente. Llega como *dependencia transitiva* de `Microsoft.Data.SqlClient`. La versión 10.0.15 tiene una vulnerabilidad de denegación de servicio (CVE-2026-128145), corregida en la **10.0.16**. `CMS.Web` la hereda porque referencia a `CMS.Infrastructure`.

**Solución.** Referenciar el paquete explícitamente con la versión corregida en Infrastructure. NuGet usa siempre la versión directa, y Web la hereda:

```bash
dotnet add src/CMS.Infrastructure package Microsoft.Bcl.Cryptography --version 10.0.16
```

Después, `dotnet build` debe terminar sin advertencias. Conviene también mantener actualizados Visual Studio y el SDK de .NET 10 (10.0.16 o superior).

**Lección.** NuGet audita las dependencias en cada restauración. Una advertencia NU190x nunca se ignora: se revisa el aviso y se fuerza una versión segura.

## 3.7 Subir los cambios con Visual Studio

**Si la carpeta de la solución es el clon del repositorio** (tiene la carpeta oculta `.git`), Visual Studio ya la reconoce como repositorio:

1. Abrir **Git > Confirmar u ocultar** (*Commit or Stash*), o la ventana **Cambios de Git** (`Ctrl+0, Ctrl+G`).
2. Revisar la lista de cambios. No deben aparecer carpetas `bin/` ni `obj/`; si aparecen, falta el `.gitignore`.
3. Escribir el mensaje: `Estructura inicial de la solución`.
4. Pulsar **Confirmar todo** (*Commit All*).
5. Pulsar **Insertar** (*Push*, la flecha hacia arriba) para enviarlo a GitHub.

**Si la solución se creó en una carpeta que no es un repositorio:**

1. **Git > Crear repositorio Git**.
2. Elegir **Remoto existente** y pegar `https://github.com/ssergiocr01/CMS.git`.
3. Pulsar **Crear e insertar**. Visual Studio hace el primer commit y lo sube.

**Buenas prácticas.** Un commit por cada parte terminada, con un mensaje que diga qué se hizo. Antes de confirmar, compilar para no subir código roto.

## 3.8 Revisión del primer commit

El commit "Estructura inicial de la solución" compila con 0 errores y 0 advertencias. Las capas, las referencias y la corrección de `Microsoft.Bcl.Cryptography` están bien. Quedan dos ajustes.

**1. Reemplazar `FluentValidation.AspNetCore`.** El paquete está **obsoleto**: su autor dejó de recomendar la validación automática en el pipeline de MVC, y su última versión (11.3.1) es anterior a FluentValidation 12. Además, en nuestra arquitectura la validación pertenece a la capa Application, no a Web. Por eso:

```bash
dotnet remove src/CMS.Web package FluentValidation.AspNetCore
dotnet add src/CMS.Application package FluentValidation.DependencyInjectionExtensions
```

Con `FluentValidation.DependencyInjectionExtensions` se registran todos los validadores con una sola línea (`AddValidatorsFromAssembly`), y los servicios de Application los ejecutan de forma explícita antes de guardar. Así la misma regla se cumple aunque los datos lleguen desde un controlador, una API o una prueba.

**2. Borrar `tests/CMS.Tests/UnitTest1.cs`.** Es la prueba de ejemplo de la plantilla; las pruebas reales llegan en la parte 1.5.

Commit sugerido: `Reemplaza FluentValidation.AspNetCore por DependencyInjectionExtensions`.

# 4. Paso 1.2: acceso a datos con Dapper y Unit of Work

## 4.1 Cómo encaja todo

| Pieza | Capa | Qué hace |
|---|---|---|
| `BaseEntity` | Domain | Campos comunes de todas las entidades: Id, estado y auditoría |
| `IUnitOfWork` | Application | Contrato para iniciar, confirmar o revertir una transacción |
| `DbSession` | Infrastructure | Una conexión SQL (y su transacción) por petición HTTP |
| `UnitOfWork` | Infrastructure | Abre y cierra la transacción sobre la `DbSession` |
| `BaseRepository` | Infrastructure | Ejecuta procedimientos almacenados con Dapper usando la sesión |
| `DependencyInjection` | Application e Infrastructure | Registra todo en el contenedor con una línea |

**La idea clave.** `DbSession` se registra como *Scoped*: hay una sola por petición HTTP. El Unit of Work y todos los repositorios reciben **la misma** sesión, así que comparten conexión y transacción. Si un servicio guarda un artículo y sus categorías, ambas operaciones entran en la misma transacción y se confirman o revierten juntas.

Los repositorios no se exponen como propiedades del Unit of Work (`uow.Articulos`). Se inyectan por separado en cada servicio, lo que mantiene el Unit of Work pequeño y no obliga a modificarlo cada vez que se agrega una entidad.

## 4.2 Ajuste de paquetes

Antes de empezar, si no se hizo en la sección 3.8:

```bash
dotnet remove src/CMS.Web package FluentValidation.AspNetCore
dotnet add src/CMS.Application package FluentValidation.DependencyInjectionExtensions
```

Y borrar `tests/CMS.Tests/UnitTest1.cs`.

## 4.3 Domain: `Common/BaseEntity.cs`

```csharp
namespace CMS.Domain.Common;

public abstract class BaseEntity
{
    public int Id { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public string? CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public string? ModificadoPor { get; set; }
}
```

`Activo` permite el **borrado lógico**: en un CMS casi nunca se elimina contenido físicamente, se desactiva.

## 4.4 Application: `Common/Interfaces/IUnitOfWork.cs`

```csharp
namespace CMS.Application.Common.Interfaces;

public interface IUnitOfWork
{
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}
```

La interfaz no menciona SQL Server ni Dapper. Application solo sabe *que* existen transacciones.

## 4.5 Application: `DependencyInjection.cs` (en la raíz del proyecto)

```csharp
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
```

`AddValidatorsFromAssembly` busca todas las clases que heredan de `AbstractValidator<T>` en el proyecto y las registra. Así no hay que registrar cada validador a mano.

## 4.6 Infrastructure: `Persistence/DbSession.cs`

```csharp
using System.Data;
using Microsoft.Data.SqlClient;

namespace CMS.Infrastructure.Persistence;

public sealed class DbSession : IAsyncDisposable
{
    private readonly string _connectionString;
    private SqlConnection? _connection;

    public DbSession(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SqlTransaction? Transaction { get; internal set; }

    public async Task<SqlConnection> GetConnectionAsync(CancellationToken ct = default)
    {
        _connection ??= new SqlConnection(_connectionString);

        if (_connection.State != ConnectionState.Open)
            await _connection.OpenAsync(ct);

        return _connection;
    }

    public async ValueTask DisposeAsync()
    {
        if (Transaction is not null)
            await Transaction.DisposeAsync();

        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}
```

- La conexión se crea y se abre **solo cuando se necesita** (perezosa).
- `Transaction` tiene `set` interno: solo el `UnitOfWork` (mismo proyecto) puede cambiarla.
- Al terminar la petición, el contenedor llama a `DisposeAsync` y cierra todo. Si quedó una transacción sin confirmar, SQL Server la revierte.

## 4.7 Infrastructure: `Persistence/UnitOfWork.cs`

```csharp
using CMS.Application.Common.Interfaces;
using Microsoft.Data.SqlClient;

namespace CMS.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly DbSession _session;

    public UnitOfWork(DbSession session)
    {
        _session = session;
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_session.Transaction is not null)
            throw new InvalidOperationException("Ya hay una transacción activa.");

        var connection = await _session.GetConnectionAsync(ct);
        _session.Transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_session.Transaction is null)
            throw new InvalidOperationException("No hay una transacción activa.");

        await _session.Transaction.CommitAsync(ct);
        await _session.Transaction.DisposeAsync();
        _session.Transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_session.Transaction is null)
            return;

        await _session.Transaction.RollbackAsync(ct);
        await _session.Transaction.DisposeAsync();
        _session.Transaction = null;
    }
}
```

## 4.8 Infrastructure: `Persistence/BaseRepository.cs`

```csharp
using System.Data;
using Dapper;

namespace CMS.Infrastructure.Persistence;

public abstract class BaseRepository
{
    private readonly DbSession _session;

    protected BaseRepository(DbSession session)
    {
        _session = session;
    }

    protected async Task<IEnumerable<T>> QueryAsync<T>(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.QueryAsync<T>(Comando(procedimiento, parametros, ct));
    }

    protected async Task<T?> QuerySingleOrDefaultAsync<T>(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<T>(Comando(procedimiento, parametros, ct));
    }

    protected async Task<int> ExecuteAsync(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.ExecuteAsync(Comando(procedimiento, parametros, ct));
    }

    protected async Task<T?> ExecuteScalarAsync<T>(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<T>(Comando(procedimiento, parametros, ct));
    }

    private CommandDefinition Comando(string procedimiento, object? parametros, CancellationToken ct) =>
        new(procedimiento, parametros, _session.Transaction,
            commandType: CommandType.StoredProcedure, cancellationToken: ct);
}
```

Cada repositorio concreto (por ejemplo `CategoriaRepository`) heredará de esta clase y solo indicará el nombre del procedimiento y sus parámetros. El método `Comando` garantiza que **todas** las llamadas usen `CommandType.StoredProcedure` y la transacción activa, si la hay.

## 4.9 Infrastructure: `DependencyInjection.cs` (en la raíz del proyecto)

```csharp
using CMS.Application.Common.Interfaces;
using CMS.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddScoped(_ => new DbSession(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
```

Infrastructure recibe la cadena de conexión como texto y no depende de `IConfiguration`. Quien sabe de configuración es Web.

## 4.10 Web: cadena de conexión y `Program.cs`

En `appsettings.Development.json`. Usamos **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`), la instancia que instala Visual Studio y que se ve en el *Explorador de objetos de SQL Server*. En JSON la barra invertida se escribe doble (`\\`):

```json
{
  "ConnectionStrings": {
    "CmsDb": "Server=(localdb)\\MSSQLLocalDB;Database=CMS;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

En `Program.cs`, agregar los `using` al inicio y el registro después de `AddControllersWithViews()`:

```csharp
using CMS.Application;
using CMS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("CmsDb")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'CmsDb'.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
```

Si falta la cadena, la aplicación falla al arrancar con un mensaje claro en lugar de fallar más tarde en la primera consulta.

## 4.11 Verificación y commit

1. `dotnet build`: 0 errores y 0 advertencias. La base de datos aún no existe; eso llega en la parte 1.3.
2. Commit desde Cambios de Git: `Agrega Dapper, Unit of Work y repositorio base`.
3. **Insertar** (Push) para subirlo a GitHub.

## 4.12 Revisión del commit de la parte 1.2

El commit "Agrega Dapper, Unit of Work y repositorio base" compila con 0 errores y 0 advertencias, y la lógica es correcta. Hay dos nombres que corregir:

| Dónde | Está | Debe ser |
|---|---|---|
| `DependencyInjection.cs` de Application y `Program.cs` | `AddAplication` | `AddApplication` |
| `DependencyInjection.cs` de Infrastructure y `Program.cs` | `AddInfrastructureAsync` | `AddInfrastructure` |

El primero es un error de tipeo. En el segundo, el sufijo `Async` se reserva por convención para métodos que devuelven `Task`; este método es síncrono y el nombre haría pensar que hay que usar `await`.

Truco de Visual Studio: poner el cursor sobre el nombre y pulsar `Ctrl+R, Ctrl+R` (Cambiar nombre). Se actualizan la definición y todas sus llamadas a la vez.

**Observaciones sin cambio obligatorio:**

- La cadena de conexión quedó en `appsettings.json` en lugar de `appsettings.Development.json`. Con LocalDB y autenticación de Windows no hay contraseñas, así que no es un riesgo. Cuando exista un servidor real, su cadena irá en *User Secrets* o en variables de entorno, nunca en el repositorio.
- Se usaron espacios de nombres con llaves (`namespace X { ... }`). Es válido. La forma de una línea (`namespace X;`) ahorra un nivel de sangría; lo importante es usar el mismo estilo en todo el proyecto.

Commit sugerido: `Corrige nombres de AddApplication y AddInfrastructure`.

# 5. Paso 1.3: base de datos con un proyecto SQL

## 5.1 Qué es un proyecto de base de datos

Un proyecto SQL guarda el **esquema de la base de datos como código**: cada esquema, tabla y procedimiento almacenado es un archivo `.sql` con su `CREATE`. Visual Studio:

- **Valida al compilar** la sintaxis y las referencias. Si un procedimiento usa una columna que no existe, la compilación falla.
- **Genera un `.dacpac`**, un paquete con el modelo completo de la base.
- **Publica comparando**: al publicar, compara el modelo con la base real y genera solo los cambios necesarios (`ALTER`, `CREATE`…). Nunca se escriben scripts de migración a mano.

Todo queda en Git junto al código C#, así que cada commit tiene la versión exacta de la base con la que funciona.

**Nota sobre el formato.** Microsoft tiene dos formatos de proyecto SQL: el original (SSDT) y el nuevo *SDK-style* (`Microsoft.Build.Sql`). Visual Studio 2026 **solo admite el formato original**, así que usaremos ese. Consecuencia práctica: la solución completa se compila desde Visual Studio (`Ctrl+Shift+B`). `dotnet build` en la terminal no sabe compilar este tipo de proyecto.

## 5.2 Requisito: componente SSDT

En el **Instalador de Visual Studio > Modificar**, verificar que esté marcada la carga de trabajo **Almacenamiento y procesamiento de datos** (incluye SQL Server Data Tools). Si no está, instalarla y reiniciar Visual Studio.

## 5.3 Crear el proyecto

1. Clic derecho sobre la solución > **Agregar > Nuevo proyecto**.
2. Buscar **Proyecto de base de datos de SQL Server** (*SQL Server Database Project*).
3. Nombre: `CMS.Database`. Ubicación: la carpeta `src` del repositorio.
4. Clic derecho en el proyecto > **Propiedades > Configuración del proyecto > Plataforma de destino**: **SQL Server 2025** (la versión de LocalDB 17). Si no aparece, elegir SQL Server 2022.
5. Crear estas carpetas dentro del proyecto (clic derecho > **Agregar > Nueva carpeta**): `Esquemas`, `Tablas`, `Procedimientos`, `Scripts`.

Para agregar cada archivo: clic derecho en la carpeta > **Agregar > Nuevo elemento** y elegir el tipo (Esquema, Tabla, Procedimiento almacenado o Script posterior a la implementación). Visual Studio crea el archivo con una plantilla; se reemplaza su contenido por el de este manual.

## 5.4 Convenciones

| Convención | Ejemplo | Motivo |
|---|---|---|
| Esquema por módulo | `cms`, luego `seg` para seguridad | Agrupa objetos y facilita permisos cuando lleguen los sistemas institucionales |
| Tablas en singular | `cms.Sitio` | Cada fila es *un* sitio |
| Procedimientos `usp_Entidad_Accion` | `cms.usp_Sitio_Listar` | Ordenados por entidad. Nunca `sp_`: SQL Server busca primero esos en `master` |
| Restricciones con nombre | `PK_Sitio`, `DF_Sitio_Activo` | Nombres estables y legibles en los errores |
| Fechas en UTC | `SYSUTCDATETIME()` | Sin problemas de zona horaria; se convierten al mostrarlas |
| Archivos `esquema.Objeto.sql` | `cms.usp_Sitio_Insertar.sql` | Se encuentra cada objeto por su nombre |

## 5.5 Esquema: `Esquemas/cms.sql`

```sql
CREATE SCHEMA [cms]
    AUTHORIZATION [dbo];
```

## 5.6 Tabla: `Tablas/cms.Sitio.sql`

La primera tabla es **Sitio**, que separa desde el inicio el sitio web público de la intranet. Sus columnas de auditoría coinciden con `BaseEntity`.

```sql
CREATE TABLE [cms].[Sitio]
(
    [Id]                    INT            IDENTITY (1, 1) NOT NULL,
    [Nombre]                NVARCHAR (100) NOT NULL,
    [Clave]                 VARCHAR (50)   NOT NULL,
    [Descripcion]           NVARCHAR (500) NULL,
    [RequiereAutenticacion] BIT            NOT NULL CONSTRAINT [DF_Sitio_RequiereAutenticacion] DEFAULT (0),
    [Activo]                BIT            NOT NULL CONSTRAINT [DF_Sitio_Activo] DEFAULT (1),
    [FechaCreacion]         DATETIME2 (0)  NOT NULL CONSTRAINT [DF_Sitio_FechaCreacion] DEFAULT (SYSUTCDATETIME()),
    [CreadoPor]             NVARCHAR (256) NULL,
    [FechaModificacion]     DATETIME2 (0)  NULL,
    [ModificadoPor]         NVARCHAR (256) NULL,
    CONSTRAINT [PK_Sitio] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Sitio_Clave] UNIQUE ([Clave])
);
```

- `Clave` es un identificador corto y único (`web`, `intranet`) que usará el código para encontrar el sitio.
- `RequiereAutenticacion` indica si el contenido solo se ve con sesión iniciada (la intranet).
- `DATETIME2(0)` guarda fecha y hora sin fracciones de segundo, suficiente para auditoría.

## 5.7 Procedimientos almacenados

`Procedimientos/cms.usp_Sitio_Listar.sql`:

```sql
CREATE PROCEDURE [cms].[usp_Sitio_Listar]
    @SoloActivos BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [Activo],
            [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [cms].[Sitio]
    WHERE   (@SoloActivos = 0 OR [Activo] = 1)
    ORDER BY [Nombre];
END
```

`Procedimientos/cms.usp_Sitio_ObtenerPorId.sql`:

```sql
CREATE PROCEDURE [cms].[usp_Sitio_ObtenerPorId]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [Activo],
            [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [cms].[Sitio]
    WHERE   [Id] = @Id;
END
```

`Procedimientos/cms.usp_Sitio_Insertar.sql`:

```sql
CREATE PROCEDURE [cms].[usp_Sitio_Insertar]
    @Nombre                NVARCHAR (100),
    @Clave                 VARCHAR (50),
    @Descripcion           NVARCHAR (500) = NULL,
    @RequiereAutenticacion BIT = 0,
    @CreadoPor             NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [cms].[Sitio] ([Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [CreadoPor])
    VALUES (@Nombre, @Clave, @Descripcion, @RequiereAutenticacion, @CreadoPor);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Id];
END
```

`Procedimientos/cms.usp_Sitio_Actualizar.sql`:

```sql
CREATE PROCEDURE [cms].[usp_Sitio_Actualizar]
    @Id                    INT,
    @Nombre                NVARCHAR (100),
    @Clave                 VARCHAR (50),
    @Descripcion           NVARCHAR (500) = NULL,
    @RequiereAutenticacion BIT,
    @ModificadoPor         NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [cms].[Sitio]
    SET     [Nombre]                = @Nombre,
            [Clave]                 = @Clave,
            [Descripcion]           = @Descripcion,
            [RequiereAutenticacion] = @RequiereAutenticacion,
            [FechaModificacion]     = SYSUTCDATETIME(),
            [ModificadoPor]         = @ModificadoPor
    WHERE   [Id] = @Id;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

`Procedimientos/cms.usp_Sitio_CambiarEstado.sql`:

```sql
CREATE PROCEDURE [cms].[usp_Sitio_CambiarEstado]
    @Id            INT,
    @Activo        BIT,
    @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [cms].[Sitio]
    SET     [Activo]            = @Activo,
            [FechaModificacion] = SYSUTCDATETIME(),
            [ModificadoPor]     = @ModificadoPor
    WHERE   [Id] = @Id;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

**Por qué `SELECT @@ROWCOUNT` y no `ExecuteAsync`.** `SET NOCOUNT ON` evita que SQL Server envíe mensajes de "n filas afectadas", lo cual es una buena práctica de rendimiento. Pero entonces `ExecuteAsync` de Dapper devuelve `-1` y no se puede saber si el registro existía. Por eso los procedimientos que modifican devuelven el número de filas con un `SELECT`, y desde C# se leerán con `ExecuteScalarAsync<int>`. Lo mismo con `Insertar`, que devuelve el `Id` nuevo con `SCOPE_IDENTITY()`.

**No hay `Eliminar`.** Se usa borrado lógico con `usp_Sitio_CambiarEstado`.

## 5.8 Datos iniciales: `Scripts/Script.PostDeployment.sql`

Agregar con **Nuevo elemento > Script posterior a la implementación** (así Visual Studio le asigna la acción de compilación *PostDeploy*). Solo puede haber uno por proyecto.

```sql
/*
 Script posterior a la implementación.
 Se ejecuta en cada publicación, por eso debe ser idempotente:
 ejecutarlo varias veces deja la base en el mismo estado.
*/

-- Sitios iniciales
IF NOT EXISTS (SELECT 1 FROM [cms].[Sitio] WHERE [Clave] = 'web')
    INSERT INTO [cms].[Sitio] ([Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [CreadoPor])
    VALUES (N'Sitio web', 'web', N'Sitio público institucional', 0, N'sistema');

IF NOT EXISTS (SELECT 1 FROM [cms].[Sitio] WHERE [Clave] = 'intranet')
    INSERT INTO [cms].[Sitio] ([Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [CreadoPor])
    VALUES (N'Intranet', 'intranet', N'Portal interno para colaboradores', 1, N'sistema');
```

El script corre en **cada** publicación, por eso cada inserción va protegida con `IF NOT EXISTS`: ejecutarlo diez veces deja la base igual que ejecutarlo una. A eso se le llama **idempotencia**.

## 5.9 Compilar y publicar en LocalDB

1. Compilar el proyecto (clic derecho > **Compilar**). Debe terminar sin errores.
2. Clic derecho > **Publicar…**
3. **Conexión de destino > Editar**: pestaña **Examinar > Local > MSSQLLocalDB**, autenticación de Windows, y marcar **Certificado de servidor de confianza** (LocalDB usa un certificado autofirmado). Dejar **vacío** el nombre de la base de datos en este diálogo: la base aún no existe y la prueba de conexión fallaría con "la base de datos especificada no existe". Probar la conexión y **Aceptar**.
4. De vuelta en la ventana **Publicar**, escribir en **Nombre de la base de datos**: `CMS` (el mismo de la cadena `CmsDb`). La publicación crea la base si no existe.
5. **Guardar perfil como…** `CMS.Database.Local.publish.xml` dentro del proyecto. La próxima vez basta con abrirlo con doble clic y pulsar **Publicar**.
6. Pulsar **Publicar** y revisar el panel *Operaciones de Data Tools*.

## 5.10 Verificación

En el **Explorador de objetos de SQL Server**, expandir `(localdb)\MSSQLLocalDB > Bases de datos > CMS`. Deben existir la tabla `cms.Sitio` y los cinco procedimientos. Clic derecho en la base > **Nueva consulta**:

```sql
EXEC cms.usp_Sitio_Listar;
```

Debe devolver dos filas: *Intranet* y *Sitio web*. Publicar una segunda vez no debe duplicarlas.

## 5.11 Commit

Commit desde Cambios de Git: `Agrega proyecto de base de datos con tabla Sitio`. Deben subirse los `.sql`, el `.sqlproj` y el cambio en `CMS.slnx`. El perfil `.publish.xml` lo ignora el `.gitignore` estándar; ver la sección 5.13 para incluirlo. Las carpetas `bin/` y `obj/` y los archivos `*.dbmdl` y `*.jfm` también quedan excluidos.

## 5.12 Problemas encontrados y su solución

**"Error al ejecutar el lote" en la primera publicación.** Al revisar el script con **Ver script**, no tenía ningún `CREATE SCHEMA`, `CREATE TABLE` ni `CREATE PROCEDURE`: pasaba directamente al script posterior, cuyo `INSERT INTO [cms].[Sitio]` fallaba porque la tabla no existía. El proyecto no estaba compilando los archivos de objetos.

**210 errores `CS0000` al compilar.** Son errores *de C#*. Los `.sql` tenían la acción de compilación **Compile**, que en los proyectos SQL se usa para código C# de SQLCLR. Por eso el compilador de C# intentaba leer SQL.

**Solución.** Seleccionar los `.sql` de `Esquemas`, `Tablas` y `Procedimientos`, abrir **Propiedades** (`F4`) y poner **Acción de compilación = Build**. `Script.PostDeployment.sql` queda en **PostDeploy**. Si un archivo se creó fuera de Visual Studio, además hay que activar **Mostrar todos los archivos** y usar **Incluir en el proyecto**.

| Acción de compilación | Uso |
|---|---|
| **Build** | Objetos de la base (esquemas, tablas, procedimientos, vistas, funciones) |
| **PostDeploy** / **PreDeploy** | Scripts que corren después o antes de publicar (uno de cada tipo por proyecto) |
| **None** | Archivos que no participan, como scripts de consulta personal |
| **Compile** | Solo código C# de SQLCLR; no lo usaremos |

**Lección.** Antes de publicar conviene pulsar **Ver script** o **Generar script** y revisar que contenga los objetos esperados.

## 5.13 Revisión del commit de la parte 1.3

El commit "Agrega proyecto de base de datos con tabla Sitio" tiene el SQL idéntico al del manual, todos los objetos con acción **Build** y el script posterior con **PostDeploy**. Quedan dos ajustes:

**1. Falta el perfil de publicación.** El `.sqlproj` referencia `CMS.Database.Local.publish.xml`, pero el archivo no se subió. En el Explorador de soluciones aparece con un círculo rojo: Git lo está **ignorando**. El `.gitignore` estándar de Visual Studio contiene la regla `*.[Pp]ublish.xml`, pensada para perfiles de publicación web que pueden incluir contraseñas. Nuestro perfil usa autenticación de Windows y no tiene secretos, así que se agrega una excepción al final del `.gitignore`:

```
# Perfiles de publicación de la base de datos (no contienen contraseñas)
!**/CMS.Database/*.publish.xml
```

El `!` niega una regla anterior. Después de guardar, el archivo aparece como nuevo en Cambios de Git. **Regla de oro:** si algún día un perfil incluye usuario y contraseña de SQL, no se sube.

**2. El proyecto quedó en la raíz del repositorio** (`CMS.Database/`) y no en `src/CMS.Database/` como los demás. En el Explorador de soluciones aparece dentro de la carpeta de solución `src`, pero en el disco está fuera. Conviene moverlo ahora, mientras es pequeño:

1. Clic derecho en `CMS.Database` > **Quitar** (solo lo quita de la solución; no borra archivos).
2. Cerrar Visual Studio y mover la carpeta `CMS.Database` dentro de `src` con el Explorador de archivos.
3. Abrir la solución, clic derecho en la carpeta de solución `src` > **Agregar > Proyecto existente** y elegir `src/CMS.Database/CMS.Database.sqlproj`.
4. Compilar y publicar con el perfil para confirmar que todo sigue funcionando.

Git detecta el movimiento como un cambio de nombre y conserva el historial de los archivos.

Commit sugerido: `Mueve CMS.Database a src y agrega perfil de publicación`.

# 6. Paso 1.4: layout del panel con AdminLTE

## 6.1 Qué vamos a hacer

Reemplazar el diseño por defecto de la plantilla MVC por el de **AdminLTE 4** (versión 4.10.5): barra superior, menú lateral oscuro, encabezado con migas de pan y pie de página. El resultado es este:

![Panel de control con AdminLTE](img/adminlte-panel.png)

**Sobre AdminLTE 4.** Está construido sobre **Bootstrap 5.3** y JavaScript puro: ya **no necesita jQuery**. Además, `adminlte.css` **incluye el CSS de Bootstrap**, así que no se carga `bootstrap.css` por separado; de Bootstrap solo se usa su JavaScript. Mantendremos jQuery en el proyecto porque lo necesitan la validación del lado del cliente y DataTables (paso 2).

## 6.2 Bibliotecas con LibMan

**LibMan** (Library Manager) viene integrado en Visual Studio y descarga archivos de un CDN a `wwwroot/lib`, guardando la lista en `libman.json`. Así queda documentado qué versión de cada biblioteca se usa.

1. Borrar la carpeta `wwwroot/lib/bootstrap` que trae la plantilla (es la 5.3.3; AdminLTE requiere 5.3.8 o superior). **No borrar** `jquery`, `jquery-validation` ni `jquery-validation-unobtrusive`.
2. Clic derecho en `CMS.Web` > **Agregar > Archivo nuevo…** (o **Nuevo elemento**) y crear `libman.json` en la raíz del proyecto con este contenido:

```json
{
  "version": "3.0",
  "defaultProvider": "jsdelivr",
  "libraries": [
    {
      "library": "admin-lte@4.10.5",
      "destination": "wwwroot/lib/admin-lte/",
      "files": [
        "dist/css/adminlte.min.css",
        "dist/css/adminlte.min.css.map",
        "dist/js/adminlte.min.js",
        "dist/js/adminlte.min.js.map"
      ]
    },
    {
      "library": "bootstrap@5.3.9",
      "destination": "wwwroot/lib/bootstrap/",
      "files": [
        "dist/js/bootstrap.bundle.min.js",
        "dist/js/bootstrap.bundle.min.js.map"
      ]
    },
    {
      "library": "bootstrap-icons@1.13.2",
      "destination": "wwwroot/lib/bootstrap-icons/",
      "files": [
        "font/bootstrap-icons.min.css",
        "font/fonts/bootstrap-icons.woff",
        "font/fonts/bootstrap-icons.woff2"
      ]
    },
    {
      "library": "overlayscrollbars@2.17.1",
      "destination": "wwwroot/lib/overlayscrollbars/",
      "files": [
        "styles/overlayscrollbars.css",
        "browser/overlayscrollbars.browser.es6.min.js"
      ]
    }
  ]
}
```

3. Al guardar, Visual Studio descarga los archivos (ver el panel **Salida > Administrador de bibliotecas**). Si no lo hace, clic derecho en `libman.json` > **Restaurar bibliotecas del lado del cliente**.

| Biblioteca | Para qué |
|---|---|
| `admin-lte` | Estilos del panel (incluye Bootstrap) y su JavaScript: menú, tarjetas, pantalla completa |
| `bootstrap` | Solo el JavaScript (`bundle` incluye Popper, necesario para menús desplegables) |
| `bootstrap-icons` | Iconos (`bi bi-...`). El CSS busca las fuentes en `fonts/`, por eso se descargan también |
| `overlayscrollbars` | Barras de desplazamiento finas en el menú lateral |

## 6.3 Limpieza de la plantilla

- Borrar `Views/Shared/_Layout.cshtml.css` (estilos del layout anterior).
- Borrar `Views/Home/Privacy.cshtml` y el método `Privacy()` de `HomeController`.
- Reemplazar el contenido de `wwwroot/css/site.css` por:

```css
/* Estilos propios del CMS. Se cargan después de AdminLTE para poder sobrescribirlo. */
```

## 6.4 El layout dividido en partes

Un layout grande es difícil de mantener. Lo dividimos en **vistas parciales**, cada una con una responsabilidad:

| Archivo | Contenido |
|---|---|
| `Views/Shared/_Layout.cshtml` | Estructura general, CSS, JavaScript y área de contenido |
| `Views/Shared/_Navbar.cshtml` | Barra superior |
| `Views/Shared/_Sidebar.cshtml` | Menú lateral |
| `Views/Shared/_Footer.cshtml` | Pie de página |

El layout las inserta con `<partial name="_Navbar" />`. Las parciales empiezan con `_` por convención: no son páginas que se abran solas.

## 6.5 `Views/Shared/_Layout.cshtml`

Reemplazar todo su contenido:

```html
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>@ViewData["Title"] | CMS</title>

    <link rel="stylesheet" href="~/lib/overlayscrollbars/styles/overlayscrollbars.css" />
    <link rel="stylesheet" href="~/lib/bootstrap-icons/font/bootstrap-icons.min.css" />
    <link rel="stylesheet" href="~/lib/admin-lte/dist/css/adminlte.min.css" />
    <link rel="stylesheet" href="~/css/site.css" asp-append-version="true" />
    @await RenderSectionAsync("Styles", required: false)
</head>
<body class="layout-fixed sidebar-expand-lg bg-body-tertiary">
    <div class="app-wrapper">
        <partial name="_Navbar" />
        <partial name="_Sidebar" />

        <main class="app-main">
            <div class="app-content-header">
                <div class="container-fluid">
                    <div class="row">
                        <div class="col-sm-6">
                            <h1 class="mb-0 fs-3">@ViewData["Title"]</h1>
                        </div>
                        <div class="col-sm-6">
                            <nav aria-label="breadcrumb">
                                <ol class="breadcrumb float-sm-end">
                                    <li class="breadcrumb-item">
                                        <a asp-controller="Home" asp-action="Index">Inicio</a>
                                    </li>
                                    @await RenderSectionAsync("Breadcrumb", required: false)
                                </ol>
                            </nav>
                        </div>
                    </div>
                </div>
            </div>

            <div class="app-content">
                <div class="container-fluid">
                    @RenderBody()
                </div>
            </div>
        </main>

        <partial name="_Footer" />
    </div>

    <script src="~/lib/jquery/dist/jquery.min.js"></script>
    <script src="~/lib/overlayscrollbars/browser/overlayscrollbars.browser.es6.min.js"></script>
    <script src="~/lib/bootstrap/dist/js/bootstrap.bundle.min.js"></script>
    <script src="~/lib/admin-lte/dist/js/adminlte.min.js"></script>
    <script src="~/js/site.js" asp-append-version="true"></script>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

- `ViewData["Title"]` se usa en la pestaña del navegador y como título de la página.
- `@RenderSectionAsync("Breadcrumb")` permite que cada vista agregue sus migas de pan después de "Inicio".
- Las secciones `Styles` y `Scripts` permiten que una vista agregue CSS o JavaScript propio (lo usaremos con DataTables y SweetAlert2).
- El orden de los scripts importa: jQuery, OverlayScrollbars, Bootstrap, AdminLTE y, por último, `site.js`.
- La plantilla original tenía `<script type="importmap"></script>` y el enlace a `CMS.Web.styles.css`. Se quitan: no usamos módulos importados ni estilos aislados por vista.

## 6.6 `Views/Shared/_Navbar.cshtml`

```html
<nav class="app-header navbar navbar-expand bg-body">
    <div class="container-fluid">
        <ul class="navbar-nav">
            <li class="nav-item">
                <a class="nav-link" data-lte-toggle="sidebar" href="#" role="button" aria-label="Mostrar u ocultar menú">
                    <i class="bi bi-list"></i>
                </a>
            </li>
            <li class="nav-item d-none d-md-block">
                <a asp-controller="Home" asp-action="Index" class="nav-link">Inicio</a>
            </li>
        </ul>

        <ul class="navbar-nav ms-auto">
            <li class="nav-item">
                <a class="nav-link" href="#" data-lte-toggle="fullscreen" aria-label="Pantalla completa">
                    <i data-lte-icon="maximize" class="bi bi-arrows-fullscreen"></i>
                    <i data-lte-icon="minimize" class="bi bi-fullscreen-exit" style="display: none"></i>
                </a>
            </li>
            <li class="nav-item">
                <span class="nav-link">
                    <i class="bi bi-person-circle me-1"></i> Invitado
                </span>
            </li>
        </ul>
    </div>
</nav>
```

`data-lte-toggle="sidebar"` y `data-lte-toggle="fullscreen"` son atributos que el JavaScript de AdminLTE reconoce: no hay que escribir código para que funcionen. "Invitado" se reemplazará por el usuario conectado en el paso 2.

## 6.7 `Views/Shared/_Sidebar.cshtml`

```html
@{
    var controlador = ViewContext.RouteData.Values["controller"]?.ToString();
    string Activo(string nombre) => controlador == nombre ? "active" : "";
}

<aside class="app-sidebar bg-body-secondary shadow" data-bs-theme="dark">
    <div class="sidebar-brand">
        <a asp-controller="Home" asp-action="Index" class="brand-link">
            <i class="bi bi-layers-half fs-4 me-2"></i>
            <span class="brand-text fw-light">CMS</span>
        </a>
    </div>

    <div class="sidebar-wrapper">
        <nav class="mt-2" aria-label="Menú principal">
            <ul class="nav sidebar-menu flex-column" data-lte-toggle="treeview" data-accordion="false">
                <li class="nav-item">
                    <a asp-controller="Home" asp-action="Index" class="nav-link @Activo("Home")">
                        <i class="nav-icon bi bi-speedometer"></i>
                        <p>Inicio</p>
                    </a>
                </li>

                <li class="nav-header">CONTENIDO</li>
                <li class="nav-item">
                    <a href="#" class="nav-link @Activo("Sitios")">
                        <i class="nav-icon bi bi-globe2"></i>
                        <p>Sitios</p>
                    </a>
                </li>
                <li class="nav-item">
                    <a href="#" class="nav-link">
                        <i class="nav-icon bi bi-file-earmark-text"></i>
                        <p>Páginas</p>
                    </a>
                </li>
                <li class="nav-item">
                    <a href="#" class="nav-link">
                        <i class="nav-icon bi bi-newspaper"></i>
                        <p>Artículos</p>
                    </a>
                </li>

                <li class="nav-header">SEGURIDAD</li>
                <li class="nav-item">
                    <a href="#" class="nav-link">
                        <i class="nav-icon bi bi-shield-lock"></i>
                        <p>
                            Seguridad
                            <i class="nav-arrow bi bi-chevron-right"></i>
                        </p>
                    </a>
                    <ul class="nav nav-treeview">
                        <li class="nav-item">
                            <a href="#" class="nav-link">
                                <i class="nav-icon bi bi-people"></i>
                                <p>Usuarios</p>
                            </a>
                        </li>
                        <li class="nav-item">
                            <a href="#" class="nav-link">
                                <i class="nav-icon bi bi-person-badge"></i>
                                <p>Roles</p>
                            </a>
                        </li>
                    </ul>
                </li>
            </ul>
        </nav>
    </div>
</aside>
```

- La función local `Activo` compara el controlador actual con el de cada opción y devuelve la clase `active` para resaltarla.
- `nav-header` crea los títulos de sección (CONTENIDO, SEGURIDAD).
- Un `li` con `ul class="nav nav-treeview"` dentro es un submenú desplegable; `nav-arrow` es la flecha que gira al abrirlo.
- Las opciones con `href="#"` se conectarán a sus controladores en los pasos 2 y 3.

## 6.8 `Views/Shared/_Footer.cshtml`

```html
<footer class="app-footer">
    <div class="float-end d-none d-sm-inline">Versión 0.1</div>
    <strong>&copy; @DateTime.Now.Year Sistema Gestor de Contenido.</strong>
</footer>
```

## 6.9 `Views/Home/Index.cshtml`

```html
@{
    ViewData["Title"] = "Panel de control";
}

@section Breadcrumb {
    <li class="breadcrumb-item active" aria-current="page">Panel de control</li>
}

<div class="row">
    <div class="col-lg-3 col-6">
        <div class="small-box text-bg-primary">
            <div class="inner">
                <h3>2</h3>
                <p>Sitios</p>
            </div>
            <i class="small-box-icon bi bi-globe2"></i>
        </div>
    </div>
    <div class="col-lg-3 col-6">
        <div class="small-box text-bg-success">
            <div class="inner">
                <h3>0</h3>
                <p>Páginas</p>
            </div>
            <i class="small-box-icon bi bi-file-earmark-text"></i>
        </div>
    </div>
    <div class="col-lg-3 col-6">
        <div class="small-box text-bg-warning">
            <div class="inner">
                <h3>0</h3>
                <p>Artículos</p>
            </div>
            <i class="small-box-icon bi bi-newspaper"></i>
        </div>
    </div>
    <div class="col-lg-3 col-6">
        <div class="small-box text-bg-danger">
            <div class="inner">
                <h3>0</h3>
                <p>Usuarios</p>
            </div>
            <i class="small-box-icon bi bi-people"></i>
        </div>
    </div>
</div>

<div class="card">
    <div class="card-header">
        <h3 class="card-title">Bienvenido</h3>
    </div>
    <div class="card-body">
        Este es el panel de administración del CMS. Desde aquí se gestionarán los sitios, las páginas, los artículos y la seguridad.
    </div>
</div>
```

Los números son fijos por ahora. Cuando existan los servicios de Application, el controlador los obtendrá de la base de datos.

## 6.10 Verificación y commit

1. Ejecutar con `F5`. Debe verse el panel de la imagen de la sección 6.1.
2. Probar el botón ☰ (oculta el menú), la pantalla completa y el submenú **Seguridad**.
3. Reducir el ancho de la ventana: por debajo de 992 px el menú se oculta y se abre con ☰.
4. Pulsar `F12` > **Consola**: no debe haber errores 404 de archivos.
5. Commit: `Agrega layout de AdminLTE 4 al panel`. Deben incluirse `libman.json` y los archivos nuevos de `wwwroot/lib`.

## 6.11 Revisión del commit de la parte 1.4

El commit "Agrega layout de AdminLTE 4 al panel" compila con 0 errores y 0 advertencias. Al ejecutarlo, el panel se ve igual que en la sección 6.1. `libman.json`, el layout y las parciales son correctos. Queda un ajuste:

**`wwwroot/css/site.css` conserva los estilos de la plantilla.** Hay dos reglas que chocan con AdminLTE:

- `body { margin-bottom: 60px; }` agrega 60 px al final de la página. Por eso aparece una barra de desplazamiento vertical aunque el contenido quepa en pantalla.
- `html { font-size: 14px; }` en pantallas pequeñas reduce todo el diseño en móviles, porque AdminLTE calcula tamaños en `rem`.

Hay que reemplazar todo el contenido del archivo por el comentario de la sección 6.3.

**Sobre el formato.** Algunas vistas quedaron con etiquetas unidas en una sola línea (por ejemplo, `</div> <i class="small-box-icon ...">`). No cambia el resultado en el navegador, pero cuesta leerlas. Si fue el formateador de Visual Studio, se puede volver a ordenar a mano o con **Editar > Avanzado > Dar formato al documento** (`Ctrl+K, Ctrl+D`) y revisar el resultado.

Commit sugerido: `Limpia estilos heredados de la plantilla`.

# 7. Paso 1.5: primeras pruebas unitarias

## 7.1 Qué es una prueba unitaria

Es un método que ejecuta **una pieza pequeña de código de forma aislada**, sin base de datos ni navegador, y comprueba que el resultado sea el esperado. Se ejecutan en milisegundos, así que se pueden correr cada vez que se cambia algo. Si un cambio rompe una regla, la prueba lo avisa antes de que llegue a producción.

Todas las pruebas siguen el patrón **AAA**:

1. **Arrange (preparar):** crear los objetos y datos.
2. **Act (actuar):** ejecutar lo que se prueba.
3. **Assert (comprobar):** verificar el resultado.

Con xUnit hay dos tipos de prueba:

- `[Fact]`: una prueba con datos fijos.
- `[Theory]` con `[InlineData(...)]`: la misma prueba repetida con distintos datos. Cada `InlineData` cuenta como una prueba.

## 7.2 Qué vamos a probar

Para tener algo con lógica que probar, agregamos la primera entidad real y su validador. Así también vemos por primera vez **FluentValidation**:

| Prueba | Qué comprueba |
|---|---|
| `SitioTests` | Valores por defecto de la entidad `Sitio` |
| `SitioValidatorTests` | Las reglas de validación de un sitio |
| `DependenciasTests` | Que se respete la regla de dependencias entre capas (sección 2.2) |

Las pruebas de `DbSession`, `UnitOfWork` y los repositorios necesitan una base de datos real. Esas son **pruebas de integración** y las veremos más adelante.

## 7.3 Domain: `Entities/Sitio.cs`

Corresponde a la tabla `cms.Sitio`. Los campos comunes (`Id`, `Activo`, auditoría) los hereda de `BaseEntity`.

```csharp
using CMS.Domain.Common;

namespace CMS.Domain.Entities;

public class Sitio : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool RequiereAutenticacion { get; set; }
}
```

## 7.4 Application: `Sitios/SitioDto.cs`

Un **DTO** (*Data Transfer Object*) es el objeto que viaja entre la interfaz y los servicios. No expone la entidad completa (por ejemplo, los campos de auditoría los llena el sistema, no el usuario). En el paso 2, Mapster convertirá entre `Sitio` y `SitioDto`.

```csharp
namespace CMS.Application.Sitios;

public class SitioDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool RequiereAutenticacion { get; set; }
    public bool Activo { get; set; }
}
```

## 7.5 Application: `Sitios/SitioValidator.cs`

```csharp
using FluentValidation;

namespace CMS.Application.Sitios;

public class SitioValidator : AbstractValidator<SitioDto>
{
    public SitioValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(x => x.Clave)
            .NotEmpty().WithMessage("La clave es obligatoria.")
            .MaximumLength(50).WithMessage("La clave no puede superar los 50 caracteres.")
            .Matches("^[a-z0-9-]+$").WithMessage("La clave solo admite minúsculas, números y guiones.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");
    }
}
```

- Cada `RuleFor` define las reglas de una propiedad, con su mensaje en español.
- Las longitudes coinciden con las columnas de la tabla (`NVARCHAR(100)`, `VARCHAR(50)`, `NVARCHAR(500)`). Así el usuario recibe un mensaje claro en lugar de un error de SQL Server.
- `Matches("^[a-z0-9-]+$")` es una expresión regular: solo minúsculas, números y guiones. La clave se usará en URLs, por ejemplo `/intranet`.
- No hay que registrar el validador: `AddValidatorsFromAssembly` (sección 4.5) lo encuentra solo.

## 7.6 Tests: `Domain/SitioTests.cs`

Crear las carpetas `Domain`, `Application` y `Arquitectura` dentro de `CMS.Tests`, igual que las capas que prueban.

```csharp
using CMS.Domain.Entities;

namespace CMS.Tests.Domain;

public class SitioTests
{
    [Fact]
    public void NuevoSitio_EstaActivoPorDefecto()
    {
        var sitio = new Sitio();

        Assert.True(sitio.Activo);
    }

    [Fact]
    public void NuevoSitio_NoRequiereAutenticacionPorDefecto()
    {
        var sitio = new Sitio();

        Assert.False(sitio.RequiereAutenticacion);
    }
}
```

## 7.7 Tests: `Application/SitioValidatorTests.cs`

```csharp
using CMS.Application.Sitios;
using FluentValidation.TestHelper;

namespace CMS.Tests.Application;

public class SitioValidatorTests
{
    private readonly SitioValidator _validator = new();

    private static SitioDto SitioValido() => new()
    {
        Nombre = "Intranet",
        Clave = "intranet",
        Descripcion = "Portal interno"
    };

    [Fact]
    public void SitioValido_NoTieneErrores()
    {
        var resultado = _validator.TestValidate(SitioValido());

        resultado.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void NombreVacio_TieneError()
    {
        var dto = SitioValido();
        dto.Nombre = "";

        var resultado = _validator.TestValidate(dto);

        resultado.ShouldHaveValidationErrorFor(x => x.Nombre)
                 .WithErrorMessage("El nombre es obligatorio.");
    }

    [Fact]
    public void NombreDemasiadoLargo_TieneError()
    {
        var dto = SitioValido();
        dto.Nombre = new string('a', 101);

        var resultado = _validator.TestValidate(dto);

        resultado.ShouldHaveValidationErrorFor(x => x.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Intranet")]
    [InlineData("sitio web")]
    [InlineData("intranet_2")]
    public void ClaveInvalida_TieneError(string clave)
    {
        var dto = SitioValido();
        dto.Clave = clave;

        var resultado = _validator.TestValidate(dto);

        resultado.ShouldHaveValidationErrorFor(x => x.Clave);
    }

    [Theory]
    [InlineData("web")]
    [InlineData("intranet")]
    [InlineData("recursos-humanos")]
    [InlineData("sitio2")]
    public void ClaveValida_NoTieneError(string clave)
    {
        var dto = SitioValido();
        dto.Clave = clave;

        var resultado = _validator.TestValidate(dto);

        resultado.ShouldNotHaveValidationErrorFor(x => x.Clave);
    }
}
```

- `FluentValidation.TestHelper` viene incluido en FluentValidation. `TestValidate`, `ShouldHaveValidationErrorFor` y `ShouldNotHaveAnyValidationErrors` hacen las pruebas muy legibles.
- `SitioValido()` crea un sitio correcto. Cada prueba cambia **una sola** propiedad, así se sabe con certeza qué regla falla.
- Los nombres siguen el formato `Escenario_ResultadoEsperado`. Cuando una prueba falla, el nombre ya explica qué se rompió.

## 7.8 Tests: `Arquitectura/DependenciasTests.cs`

```csharp
using System.Reflection;
using CMS.Application.Sitios;
using CMS.Domain.Common;

namespace CMS.Tests.Arquitectura;

public class DependenciasTests
{
    private static readonly Assembly Domain = typeof(BaseEntity).Assembly;
    private static readonly Assembly Application = typeof(SitioDto).Assembly;

    private static IEnumerable<string> Referencias(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!);

    [Theory]
    [InlineData("CMS.Application")]
    [InlineData("CMS.Infrastructure")]
    [InlineData("CMS.Web")]
    public void Domain_NoDependeDeOtrasCapas(string capa)
    {
        Assert.DoesNotContain(capa, Referencias(Domain));
    }

    [Theory]
    [InlineData("CMS.Infrastructure")]
    [InlineData("CMS.Web")]
    [InlineData("Dapper")]
    [InlineData("Microsoft.Data.SqlClient")]
    public void Application_NoDependeDeInfraestructuraNiWeb(string ensamblado)
    {
        Assert.DoesNotContain(ensamblado, Referencias(Application));
    }
}
```

Estas pruebas **protegen la arquitectura**. Si algún día alguien usa Dapper dentro de Application o referencia Infrastructure desde Domain, fallan. `GetReferencedAssemblies()` devuelve los ensamblados que el código compilado usa realmente.

## 7.9 Ejecutar las pruebas

1. **Prueba > Explorador de pruebas** (`Ctrl+E, T`).
2. Pulsar **Ejecutar todas las pruebas** (`Ctrl+R, A`).
3. Resultado esperado: **20 pruebas superadas**. Las `Theory` se muestran agrupadas, con una entrada por cada `InlineData`.

**Ejercicio recomendado:** cambiar temporalmente `MaximumLength(100)` por `MaximumLength(200)` en el validador y volver a ejecutar. La prueba `NombreDemasiadoLargo_TieneError` debe fallar. Después, deshacer el cambio. Así se comprueba que la prueba realmente vigila la regla.

## 7.10 Commit

`Agrega entidad Sitio, validador y primeras pruebas unitarias`.

Con esto se completa el **paso 1**: la solución en capas, el acceso a datos, la base de datos, el layout y las pruebas.

# 8. Paso 2: seguridad con ASP.NET Identity

## 8.1 Qué es ASP.NET Identity y cómo lo usaremos

**ASP.NET Identity** es el sistema de usuarios de .NET. Resuelve lo difícil de la seguridad: guarda las contraseñas con un **hash** seguro (nunca en texto), bloquea la cuenta tras varios intentos fallidos, gestiona roles y crea la cookie de sesión.

Identity separa **la lógica** del **almacenamiento**:

- La lógica la ponen clases como `UserManager<T>`, `RoleManager<T>` y `SignInManager<T>`.
- El almacenamiento lo hacen los **stores** (`IUserStore`, `IRoleStore`…), que son interfaces.

La plantilla habitual usa stores de Entity Framework. Nosotros **escribiremos los nuestros con Dapper y procedimientos almacenados**. Así seguimos la misma arquitectura del resto del proyecto, y se entiende qué hace Identity por dentro.

## 8.2 Plan del paso 2

| Parte | Contenido |
|---|---|
| **2.1** | Esquema `seg`: tablas de usuarios, roles y su relación, con los roles iniciales |
| 2.2 | Procedimientos almacenados de usuarios y roles |
| 2.3 | Entidades `Usuario` y `Rol`, y los stores de Identity con Dapper |
| 2.4 | Login, logout, primer usuario administrador y protección del panel |
| 2.5 | CRUD de usuarios: el patrón con DataTables, Mapster, FluentValidation y SweetAlert2 |

## 8.3 Parte 2.1: diseño de las tablas

Identity necesita guardar ciertos datos de cada usuario. Les damos nombres en español, y en la parte 2.3 los stores harán la traducción:

| Columna | Para qué la usa Identity |
|---|---|
| `NombreUsuario` / `NombreUsuarioNormalizado` | Nombre de inicio de sesión. La versión normalizada (en mayúsculas) permite buscar sin distinguir mayúsculas y minúsculas |
| `Correo` / `CorreoNormalizado` / `CorreoConfirmado` | Correo electrónico y si fue verificado |
| `PasswordHash` | La contraseña transformada con un hash irreversible (PBKDF2). Nunca se guarda la contraseña |
| `SecurityStamp` | Cambia cuando cambian las credenciales. Invalida las sesiones abiertas, por ejemplo al cambiar la contraseña |
| `ConcurrencyStamp` | Detecta si dos personas editan el mismo registro a la vez |
| `BloqueoHabilitado` / `FinBloqueo` / `IntentosFallidos` | Bloqueo temporal tras varios intentos de contraseña incorrecta |

`NombreCompleto` y los campos de auditoría son nuestros.

**Por qué columnas normalizadas.** Identity no busca "Sergio" sino "SERGIO". Con la restricción `UNIQUE` sobre la columna normalizada, la base impide que existan "sergio" y "Sergio" como usuarios distintos, y la búsqueda usa un índice.

## 8.4 `Esquemas/seg.sql`

En `CMS.Database`, carpeta `Esquemas`, agregar un nuevo elemento de tipo Esquema:

```sql
CREATE SCHEMA [seg]
    AUTHORIZATION [dbo];
```

## 8.5 `Tablas/seg.Usuario.sql`

```sql
CREATE TABLE [seg].[Usuario]
(
    [Id]                       INT                IDENTITY (1, 1) NOT NULL,
    [NombreUsuario]            NVARCHAR (256)     NOT NULL,
    [NombreUsuarioNormalizado] NVARCHAR (256)     NOT NULL,
    [Correo]                   NVARCHAR (256)     NOT NULL,
    [CorreoNormalizado]        NVARCHAR (256)     NOT NULL,
    [CorreoConfirmado]         BIT                NOT NULL CONSTRAINT [DF_Usuario_CorreoConfirmado] DEFAULT (0),
    [NombreCompleto]           NVARCHAR (150)     NOT NULL,
    [PasswordHash]             NVARCHAR (MAX)     NULL,
    [SecurityStamp]            NVARCHAR (100)     NULL,
    [ConcurrencyStamp]         NVARCHAR (100)     NULL,
    [BloqueoHabilitado]        BIT                NOT NULL CONSTRAINT [DF_Usuario_BloqueoHabilitado] DEFAULT (1),
    [FinBloqueo]               DATETIMEOFFSET (0) NULL,
    [IntentosFallidos]         INT                NOT NULL CONSTRAINT [DF_Usuario_IntentosFallidos] DEFAULT (0),
    [Activo]                   BIT                NOT NULL CONSTRAINT [DF_Usuario_Activo] DEFAULT (1),
    [FechaCreacion]            DATETIME2 (0)      NOT NULL CONSTRAINT [DF_Usuario_FechaCreacion] DEFAULT (SYSUTCDATETIME()),
    [CreadoPor]                NVARCHAR (256)     NULL,
    [FechaModificacion]        DATETIME2 (0)      NULL,
    [ModificadoPor]            NVARCHAR (256)     NULL,
    CONSTRAINT [PK_Usuario] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Usuario_NombreUsuarioNormalizado] UNIQUE ([NombreUsuarioNormalizado]),
    CONSTRAINT [UQ_Usuario_CorreoNormalizado] UNIQUE ([CorreoNormalizado])
);
```

- `PasswordHash` es `NVARCHAR(MAX)` porque el formato del hash puede crecer en versiones futuras de Identity.
- `FinBloqueo` es `DATETIMEOFFSET` porque Identity trabaja con `DateTimeOffset` (fecha con zona horaria).

## 8.6 `Tablas/seg.Rol.sql`

```sql
CREATE TABLE [seg].[Rol]
(
    [Id]                INT            IDENTITY (1, 1) NOT NULL,
    [Nombre]            NVARCHAR (256) NOT NULL,
    [NombreNormalizado] NVARCHAR (256) NOT NULL,
    [Descripcion]       NVARCHAR (500) NULL,
    [ConcurrencyStamp]  NVARCHAR (100) NULL,
    [Activo]            BIT            NOT NULL CONSTRAINT [DF_Rol_Activo] DEFAULT (1),
    [FechaCreacion]     DATETIME2 (0)  NOT NULL CONSTRAINT [DF_Rol_FechaCreacion] DEFAULT (SYSUTCDATETIME()),
    [CreadoPor]         NVARCHAR (256) NULL,
    [FechaModificacion] DATETIME2 (0)  NULL,
    [ModificadoPor]     NVARCHAR (256) NULL,
    CONSTRAINT [PK_Rol] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [UQ_Rol_NombreNormalizado] UNIQUE ([NombreNormalizado])
);
```

## 8.7 `Tablas/seg.UsuarioRol.sql`

Relación de muchos a muchos: un usuario puede tener varios roles, y un rol tiene varios usuarios.

```sql
CREATE TABLE [seg].[UsuarioRol]
(
    [UsuarioId] INT NOT NULL,
    [RolId]     INT NOT NULL,
    CONSTRAINT [PK_UsuarioRol] PRIMARY KEY CLUSTERED ([UsuarioId] ASC, [RolId] ASC),
    CONSTRAINT [FK_UsuarioRol_Usuario] FOREIGN KEY ([UsuarioId]) REFERENCES [seg].[Usuario] ([Id]),
    CONSTRAINT [FK_UsuarioRol_Rol] FOREIGN KEY ([RolId]) REFERENCES [seg].[Rol] ([Id])
);
GO

CREATE NONCLUSTERED INDEX [IX_UsuarioRol_RolId]
    ON [seg].[UsuarioRol] ([RolId] ASC);
```

- La clave primaria compuesta `(UsuarioId, RolId)` impide asignar el mismo rol dos veces.
- Las **claves foráneas** impiden asignar un rol a un usuario inexistente.
- El índice por `RolId` acelera la consulta inversa, "qué usuarios tienen este rol". La consulta por usuario ya la cubre la clave primaria, porque empieza por `UsuarioId`.
- Un archivo puede tener varias instrucciones separadas por `GO`. Es habitual poner los índices de una tabla en su mismo archivo.

## 8.8 Roles iniciales en `Script.PostDeployment.sql`

Agregar **al final** del script existente:

```sql
-- Roles iniciales
IF NOT EXISTS (SELECT 1 FROM [seg].[Rol] WHERE [NombreNormalizado] = N'ADMINISTRADOR')
    INSERT INTO [seg].[Rol] ([Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp], [CreadoPor])
    VALUES (N'Administrador', N'ADMINISTRADOR', N'Acceso total al sistema', CONVERT(NVARCHAR(100), NEWID()), N'sistema');

IF NOT EXISTS (SELECT 1 FROM [seg].[Rol] WHERE [NombreNormalizado] = N'EDITOR')
    INSERT INTO [seg].[Rol] ([Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp], [CreadoPor])
    VALUES (N'Editor', N'EDITOR', N'Crea y publica contenido', CONVERT(NVARCHAR(100), NEWID()), N'sistema');
```

El **usuario** administrador no se crea aquí: su contraseña debe pasar por el hash de Identity, así que lo creará la aplicación en la parte 2.4.

## 8.9 Publicar y verificar

1. Verificar que los cuatro archivos nuevos tengan **Acción de compilación = Build**.
2. Compilar `CMS.Database` y publicar con el perfil `CMS.Database.Local.publish.xml`. Como la base ya existe, esta vez Visual Studio **solo agrega** lo nuevo: no borra los sitios.
3. En una consulta nueva sobre `CMS`:

```sql
SELECT Id, Nombre, NombreNormalizado FROM seg.Rol;
```

Debe devolver *Administrador* y *Editor*.

4. Commit: `Agrega esquema de seguridad con usuarios y roles`.

## 8.10 Revisión del commit de la parte 2.1

El SQL de "Agrega esquema de seguridad con usuarios y roles" es idéntico al del manual. Hay dos observaciones:

**1. `seg.UsuarioRol.sql` quedó con la acción de compilación `None`.** En el `.sqlproj` aparece como `<None Include="Tablas\seg.UsuarioRol.sql" />`, así que la tabla **no se crea** al publicar. Hay que seleccionar el archivo, pulsar `F4` y cambiar **Acción de compilación** a **Build**. Luego publicar de nuevo y comprobar en el Explorador de objetos que exista `seg.UsuarioRol`. Los procedimientos de la parte 2.2 la usan: sin ella, el proyecto no compila.

**2. PDF del manual en el repositorio.** `docs/manual-cms.pdf` ocupa unos 10 MB, y Git guarda **cada versión completa** de un archivo binario. Tras varias actualizaciones el repositorio pesaría cientos de MB. Conviene versionar solo `docs/manual-cms.md`, que es texto (Git guarda únicamente las diferencias), y excluir el PDF agregando al `.gitignore`:

```
docs/*.pdf
```

Para dejar de seguir el que ya está subido: en Cambios de Git, clic derecho sobre el archivo > **Eliminar** del índice, o en la terminal `git rm --cached docs/manual-cms.pdf`. El archivo sigue en el disco.

# 9. Parte 2.2: procedimientos almacenados de seguridad

## 9.1 Qué necesita cada store

Los stores de Identity (parte 2.3) tienen métodos fijos. Cada procedimiento existe porque un método lo necesita:

| Método de Identity | Procedimiento |
|---|---|
| `CreateAsync` (usuario) | `seg.usp_Usuario_Insertar` |
| `UpdateAsync` (usuario) | `seg.usp_Usuario_Actualizar` |
| `DeleteAsync` (usuario) | `seg.usp_Usuario_CambiarEstado` (borrado lógico) |
| `FindByIdAsync` | `seg.usp_Usuario_ObtenerPorId` |
| `FindByNameAsync` | `seg.usp_Usuario_ObtenerPorNombreUsuario` |
| `FindByEmailAsync` | `seg.usp_Usuario_ObtenerPorCorreo` |
| `AddToRoleAsync` / `RemoveFromRoleAsync` | `seg.usp_UsuarioRol_Agregar` / `seg.usp_UsuarioRol_Quitar` |
| `GetRolesAsync` / `IsInRoleAsync` | `seg.usp_UsuarioRol_ListarRoles` / `seg.usp_UsuarioRol_Existe` |
| `GetUsersInRoleAsync` | `seg.usp_UsuarioRol_ListarUsuarios` |
| `CreateAsync`, `UpdateAsync`, `DeleteAsync` (rol) | `seg.usp_Rol_Insertar`, `seg.usp_Rol_Actualizar`, `seg.usp_Rol_CambiarEstado` |
| `FindByIdAsync`, `FindByNameAsync` (rol) | `seg.usp_Rol_ObtenerPorId`, `seg.usp_Rol_ObtenerPorNombre` |
| Listado de roles (pantallas) | `seg.usp_Rol_Listar` |

Son 17 archivos en la carpeta `Procedimientos`. **Truco para agregarlos más rápido:** copiar los `.sql` en la carpeta del proyecto con el Explorador de archivos y, en Visual Studio, activar **Mostrar todos los archivos**, seleccionarlos y usar **Incluir en el proyecto**. Después verificar que la acción de compilación sea **Build**.

## 9.2 Concurrencia optimista

Si dos administradores abren el mismo usuario y guardan uno después del otro, el segundo sobrescribiría los cambios del primero sin saberlo. Identity lo evita con `ConcurrencyStamp`, un valor que **cambia en cada actualización**:

1. Al leer el usuario se obtiene su `ConcurrencyStamp` actual.
2. Al guardar se envían el sello leído (`@ConcurrencyStampActual`) y uno nuevo (`@ConcurrencyStampNuevo`).
3. El `UPDATE` solo afecta la fila si el sello en la base **sigue siendo el que se leyó**.
4. Si alguien guardó antes, el sello ya cambió, el `UPDATE` afecta 0 filas y el store devolverá un error de concurrencia.

Se llama *optimista* porque no bloquea el registro mientras se edita: supone que los choques son raros y solo los detecta al guardar.

## 9.3 Usuarios

`Procedimientos/seg.usp_Usuario_Insertar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Usuario_Insertar]
    @NombreUsuario            NVARCHAR (256),
    @NombreUsuarioNormalizado NVARCHAR (256),
    @Correo                   NVARCHAR (256),
    @CorreoNormalizado        NVARCHAR (256),
    @CorreoConfirmado         BIT,
    @NombreCompleto           NVARCHAR (150),
    @PasswordHash             NVARCHAR (MAX) = NULL,
    @SecurityStamp            NVARCHAR (100) = NULL,
    @ConcurrencyStamp         NVARCHAR (100) = NULL,
    @BloqueoHabilitado        BIT,
    @FinBloqueo               DATETIMEOFFSET (0) = NULL,
    @IntentosFallidos         INT,
    @CreadoPor                NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [seg].[Usuario]
        ([NombreUsuario], [NombreUsuarioNormalizado], [Correo], [CorreoNormalizado], [CorreoConfirmado],
         [NombreCompleto], [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
         [BloqueoHabilitado], [FinBloqueo], [IntentosFallidos], [CreadoPor])
    VALUES
        (@NombreUsuario, @NombreUsuarioNormalizado, @Correo, @CorreoNormalizado, @CorreoConfirmado,
         @NombreCompleto, @PasswordHash, @SecurityStamp, @ConcurrencyStamp,
         @BloqueoHabilitado, @FinBloqueo, @IntentosFallidos, @CreadoPor);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Id];
END
```

`Procedimientos/seg.usp_Usuario_Actualizar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Usuario_Actualizar]
    @Id                       INT,
    @NombreUsuario            NVARCHAR (256),
    @NombreUsuarioNormalizado NVARCHAR (256),
    @Correo                   NVARCHAR (256),
    @CorreoNormalizado        NVARCHAR (256),
    @CorreoConfirmado         BIT,
    @NombreCompleto           NVARCHAR (150),
    @PasswordHash             NVARCHAR (MAX) = NULL,
    @SecurityStamp            NVARCHAR (100) = NULL,
    @ConcurrencyStampActual   NVARCHAR (100) = NULL,
    @ConcurrencyStampNuevo    NVARCHAR (100),
    @BloqueoHabilitado        BIT,
    @FinBloqueo               DATETIMEOFFSET (0) = NULL,
    @IntentosFallidos         INT,
    @ModificadoPor            NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [seg].[Usuario]
    SET     [NombreUsuario]            = @NombreUsuario,
            [NombreUsuarioNormalizado] = @NombreUsuarioNormalizado,
            [Correo]                   = @Correo,
            [CorreoNormalizado]        = @CorreoNormalizado,
            [CorreoConfirmado]         = @CorreoConfirmado,
            [NombreCompleto]           = @NombreCompleto,
            [PasswordHash]             = @PasswordHash,
            [SecurityStamp]            = @SecurityStamp,
            [ConcurrencyStamp]         = @ConcurrencyStampNuevo,
            [BloqueoHabilitado]        = @BloqueoHabilitado,
            [FinBloqueo]               = @FinBloqueo,
            [IntentosFallidos]         = @IntentosFallidos,
            [FechaModificacion]        = SYSUTCDATETIME(),
            [ModificadoPor]            = @ModificadoPor
    WHERE   [Id] = @Id
      AND   ([ConcurrencyStamp] = @ConcurrencyStampActual
             OR ([ConcurrencyStamp] IS NULL AND @ConcurrencyStampActual IS NULL));

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

La condición `OR ([ConcurrencyStamp] IS NULL AND @ConcurrencyStampActual IS NULL)` cubre el caso de un registro que nunca tuvo sello: en SQL, `NULL = NULL` no es verdadero.

`Procedimientos/seg.usp_Usuario_CambiarEstado.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Usuario_CambiarEstado]
    @Id            INT,
    @Activo        BIT,
    @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [seg].[Usuario]
    SET     [Activo]            = @Activo,
            [FechaModificacion] = SYSUTCDATETIME(),
            [ModificadoPor]     = @ModificadoPor
    WHERE   [Id] = @Id;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

`Procedimientos/seg.usp_Usuario_ObtenerPorId.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Usuario_ObtenerPorId]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [NombreUsuario], [NombreUsuarioNormalizado], [Correo], [CorreoNormalizado], [CorreoConfirmado],
            [NombreCompleto], [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
            [BloqueoHabilitado], [FinBloqueo], [IntentosFallidos],
            [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [seg].[Usuario]
    WHERE   [Id] = @Id;
END
```

`Procedimientos/seg.usp_Usuario_ObtenerPorNombreUsuario.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Usuario_ObtenerPorNombreUsuario]
    @NombreUsuarioNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [NombreUsuario], [NombreUsuarioNormalizado], [Correo], [CorreoNormalizado], [CorreoConfirmado],
            [NombreCompleto], [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
            [BloqueoHabilitado], [FinBloqueo], [IntentosFallidos],
            [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [seg].[Usuario]
    WHERE   [NombreUsuarioNormalizado] = @NombreUsuarioNormalizado;
END
```

`Procedimientos/seg.usp_Usuario_ObtenerPorCorreo.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Usuario_ObtenerPorCorreo]
    @CorreoNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [NombreUsuario], [NombreUsuarioNormalizado], [Correo], [CorreoNormalizado], [CorreoConfirmado],
            [NombreCompleto], [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
            [BloqueoHabilitado], [FinBloqueo], [IntentosFallidos],
            [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [seg].[Usuario]
    WHERE   [CorreoNormalizado] = @CorreoNormalizado;
END
```

Las búsquedas devuelven también los usuarios inactivos. En la parte 2.4 el login rechazará a quien tenga `Activo = 0`, con un mensaje claro.

## 9.4 Roles de un usuario

`Procedimientos/seg.usp_UsuarioRol_Agregar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_UsuarioRol_Agregar]
    @UsuarioId           INT,
    @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [seg].[UsuarioRol] ([UsuarioId], [RolId])
    SELECT  @UsuarioId, r.[Id]
    FROM    [seg].[Rol] AS r
    WHERE   r.[NombreNormalizado] = @RolNombreNormalizado
      AND   NOT EXISTS (SELECT 1
                        FROM   [seg].[UsuarioRol] AS ur
                        WHERE  ur.[UsuarioId] = @UsuarioId
                          AND  ur.[RolId] = r.[Id]);

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

`INSERT … SELECT` busca el rol por su nombre normalizado y, gracias a `NOT EXISTS`, no falla si el usuario ya lo tenía. Si el rol no existe, inserta 0 filas.

`Procedimientos/seg.usp_UsuarioRol_Quitar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_UsuarioRol_Quitar]
    @UsuarioId           INT,
    @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    DELETE  ur
    FROM    [seg].[UsuarioRol] AS ur
            INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
    WHERE   ur.[UsuarioId] = @UsuarioId
      AND   r.[NombreNormalizado] = @RolNombreNormalizado;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

`Procedimientos/seg.usp_UsuarioRol_ListarRoles.sql`:

```sql
CREATE PROCEDURE [seg].[usp_UsuarioRol_ListarRoles]
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  r.[Nombre]
    FROM    [seg].[UsuarioRol] AS ur
            INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
    WHERE   ur.[UsuarioId] = @UsuarioId
      AND   r.[Activo] = 1
    ORDER BY r.[Nombre];
END
```

`Procedimientos/seg.usp_UsuarioRol_Existe.sql`:

```sql
CREATE PROCEDURE [seg].[usp_UsuarioRol_Existe]
    @UsuarioId           INT,
    @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS (SELECT 1
                                  FROM   [seg].[UsuarioRol] AS ur
                                         INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
                                  WHERE  ur.[UsuarioId] = @UsuarioId
                                    AND  r.[NombreNormalizado] = @RolNombreNormalizado
                                    AND  r.[Activo] = 1)
                     THEN 1 ELSE 0 END AS BIT) AS [Existe];
END
```

`Procedimientos/seg.usp_UsuarioRol_ListarUsuarios.sql`:

```sql
CREATE PROCEDURE [seg].[usp_UsuarioRol_ListarUsuarios]
    @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  u.[Id], u.[NombreUsuario], u.[NombreUsuarioNormalizado], u.[Correo], u.[CorreoNormalizado], u.[CorreoConfirmado],
            u.[NombreCompleto], u.[PasswordHash], u.[SecurityStamp], u.[ConcurrencyStamp],
            u.[BloqueoHabilitado], u.[FinBloqueo], u.[IntentosFallidos],
            u.[Activo], u.[FechaCreacion], u.[CreadoPor], u.[FechaModificacion], u.[ModificadoPor]
    FROM    [seg].[Usuario] AS u
            INNER JOIN [seg].[UsuarioRol] AS ur ON ur.[UsuarioId] = u.[Id]
            INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
    WHERE   r.[NombreNormalizado] = @RolNombreNormalizado
    ORDER BY u.[NombreUsuario];
END
```

Los roles inactivos no se devuelven en `ListarRoles` ni cuentan en `Existe`: desactivar un rol le quita el permiso a todos sus usuarios sin borrar las asignaciones.

## 9.5 Roles

`Procedimientos/seg.usp_Rol_Insertar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Rol_Insertar]
    @Nombre            NVARCHAR (256),
    @NombreNormalizado NVARCHAR (256),
    @Descripcion       NVARCHAR (500) = NULL,
    @ConcurrencyStamp  NVARCHAR (100) = NULL,
    @CreadoPor         NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [seg].[Rol] ([Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp], [CreadoPor])
    VALUES (@Nombre, @NombreNormalizado, @Descripcion, @ConcurrencyStamp, @CreadoPor);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Id];
END
```

`Procedimientos/seg.usp_Rol_Actualizar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Rol_Actualizar]
    @Id                     INT,
    @Nombre                 NVARCHAR (256),
    @NombreNormalizado      NVARCHAR (256),
    @Descripcion            NVARCHAR (500) = NULL,
    @ConcurrencyStampActual NVARCHAR (100) = NULL,
    @ConcurrencyStampNuevo  NVARCHAR (100),
    @ModificadoPor          NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [seg].[Rol]
    SET     [Nombre]            = @Nombre,
            [NombreNormalizado] = @NombreNormalizado,
            [Descripcion]       = @Descripcion,
            [ConcurrencyStamp]  = @ConcurrencyStampNuevo,
            [FechaModificacion] = SYSUTCDATETIME(),
            [ModificadoPor]     = @ModificadoPor
    WHERE   [Id] = @Id
      AND   ([ConcurrencyStamp] = @ConcurrencyStampActual
             OR ([ConcurrencyStamp] IS NULL AND @ConcurrencyStampActual IS NULL));

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

`Procedimientos/seg.usp_Rol_CambiarEstado.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Rol_CambiarEstado]
    @Id            INT,
    @Activo        BIT,
    @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [seg].[Rol]
    SET     [Activo]            = @Activo,
            [FechaModificacion] = SYSUTCDATETIME(),
            [ModificadoPor]     = @ModificadoPor
    WHERE   [Id] = @Id;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
```

`Procedimientos/seg.usp_Rol_ObtenerPorId.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Rol_ObtenerPorId]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp],
            [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [seg].[Rol]
    WHERE   [Id] = @Id;
END
```

`Procedimientos/seg.usp_Rol_ObtenerPorNombre.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Rol_ObtenerPorNombre]
    @NombreNormalizado NVARCHAR (256)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp],
            [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [seg].[Rol]
    WHERE   [NombreNormalizado] = @NombreNormalizado;
END
```

`Procedimientos/seg.usp_Rol_Listar.sql`:

```sql
CREATE PROCEDURE [seg].[usp_Rol_Listar]
    @SoloActivos BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp],
            [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [seg].[Rol]
    WHERE   (@SoloActivos = 0 OR [Activo] = 1)
    ORDER BY [Nombre];
END
```

## 9.6 Publicar, probar y commit

1. Compilar `CMS.Database`: 0 errores. Si aparece un error de objeto no encontrado sobre `seg.UsuarioRol`, falta el ajuste de la sección 8.10.
2. Publicar con el perfil.
3. Prueba rápida en una consulta nueva. Crea un usuario de prueba, le asigna el rol Editor, lo consulta y al final lo borra:

```sql
DECLARE @Id INT;
DECLARE @t TABLE (Id INT);

INSERT INTO @t EXEC seg.usp_Usuario_Insertar
    @NombreUsuario = N'prueba', @NombreUsuarioNormalizado = N'PRUEBA',
    @Correo = N'prueba@cms.local', @CorreoNormalizado = N'PRUEBA@CMS.LOCAL',
    @CorreoConfirmado = 0, @NombreCompleto = N'Usuario de prueba',
    @BloqueoHabilitado = 1, @IntentosFallidos = 0;
SELECT @Id = Id FROM @t;

EXEC seg.usp_UsuarioRol_Agregar @UsuarioId = @Id, @RolNombreNormalizado = N'EDITOR';
EXEC seg.usp_UsuarioRol_ListarRoles @UsuarioId = @Id;            -- Editor
EXEC seg.usp_UsuarioRol_Existe @UsuarioId = @Id, @RolNombreNormalizado = N'EDITOR';  -- 1

DELETE FROM seg.UsuarioRol WHERE UsuarioId = @Id;
DELETE FROM seg.Usuario WHERE Id = @Id;
```

4. Commit: `Agrega procedimientos almacenados de usuarios y roles`.

## 9.7 Revisión del commit de la parte 2.2

"Agrega procedimientos almacenados de usuarios y roles" está bien: `seg.UsuarioRol.sql` ya tiene acción **Build**, los 28 objetos del proyecto compilan y los 17 procedimientos coinciden con el manual. Algunas líneas quedaron partidas al copiar desde el PDF, por ejemplo `ur.` y `[RolId]` en líneas distintas. SQL Server lo acepta, pero para copiar código es mejor usar el archivo `.md`, que conserva las líneas completas.

**Los PDF siguen en el repositorio.** La regla `docs/*.pdf` del `.gitignore` evita que se agreguen PDF **nuevos**, pero no saca los que Git ya seguía (`docs/manual-cms.pdf` y `docs/Manual-CMS-v0.15.pdf`). Para dejar de seguirlos sin borrarlos del disco, en la terminal de Visual Studio (**Ver > Terminal**):

```bash
git rm --cached docs/*.pdf
```

Después, commit: `Deja de versionar los PDF del manual`.

# 10. Parte 2.3: entidades y stores de Identity

## 10.1 El diseño

```
UserManager<Usuario>  ──usa──►  IUserStore<Usuario>  ◄──implementa──  UsuarioStore (Dapper)
RoleManager<Rol>      ──usa──►  IRoleStore<Rol>      ◄──implementa──  RolStore (Dapper)
```

- **`Usuario` y `Rol` viven en Domain y no heredan de `IdentityUser`.** Son clases normales. Así el dominio no depende de ninguna biblioteca de ASP.NET, y la prueba `Domain_NoDependeDeOtrasCapas` sigue pasando. `UserManager<T>` acepta cualquier clase como usuario: solo necesita un store que sepa leerla y guardarla.
- **Los stores viven en Infrastructure**, porque usan Dapper y SQL Server. Heredan de `BaseRepository` y reciben la misma `DbSession` de la petición, así que pueden participar en las transacciones del Unit of Work.
- Cada interfaz que implementa el store **activa una función** de Identity:

| Interfaz | Habilita |
|---|---|
| `IUserStore` | Crear, actualizar, eliminar y buscar usuarios (obligatoria) |
| `IUserPasswordStore` | Contraseñas con hash |
| `IUserEmailStore` | Correo y búsqueda por correo |
| `IUserSecurityStampStore` | Invalidar sesiones al cambiar credenciales |
| `IUserLockoutStore` | Bloqueo tras intentos fallidos |
| `IUserRoleStore` | Roles del usuario |

## 10.2 Paquete NuGet

Las interfaces de Identity están en `Microsoft.Extensions.Identity.Core`. Se fija la versión **10.0.16**, la que corresponde a .NET 10. Sin `--version`, NuGet instalaría la 11.x, que es para .NET 11:

```bash
dotnet add src/CMS.Infrastructure package Microsoft.Extensions.Identity.Core --version 10.0.16
```

`CMS.Web` no necesita paquete: ASP.NET Core ya incluye Identity.

## 10.3 Domain: `Entities/Usuario.cs`

```csharp
using CMS.Domain.Common;

namespace CMS.Domain.Entities;

public class Usuario : BaseEntity
{
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreUsuarioNormalizado { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string CorreoNormalizado { get; set; } = string.Empty;
    public bool CorreoConfirmado { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? SecurityStamp { get; set; }
    public string? ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString();
    public bool BloqueoHabilitado { get; set; } = true;
    public DateTimeOffset? FinBloqueo { get; set; }
    public int IntentosFallidos { get; set; }
}
```

Las propiedades tienen **exactamente los mismos nombres que las columnas** de `seg.Usuario`. Así Dapper las llena solo, sin configuración. `ConcurrencyStamp` nace con un GUID, igual que en `IdentityUser`.

## 10.4 Domain: `Entities/Rol.cs`

```csharp
using CMS.Domain.Common;

namespace CMS.Domain.Entities;

public class Rol : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string NombreNormalizado { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString();
}
```

## 10.5 Infrastructure: `Identity/UsuarioStore.cs`

Es el archivo más largo hasta ahora, pero la mayoría de los métodos solo leen o escriben una propiedad. Lo importante:

- **Los métodos `Set…` no guardan en la base.** Solo cambian el objeto en memoria. `UserManager` los llama y al final ejecuta **un solo** `UpdateAsync`, que guarda todo junto. Por ejemplo, al cambiar la contraseña, `UserManager` llama a `SetPasswordHashAsync`, luego a `SetSecurityStampAsync` y por último a `UpdateAsync`.
- **`UpdateAsync` aplica la concurrencia optimista** de la sección 9.2: envía el sello actual y uno nuevo, y si el procedimiento devuelve 0 filas responde con `ConcurrencyFailure()`.
- **`DeleteAsync` hace borrado lógico** (`Activo = 0`).
- **`IdentityErrorDescriber`** genera los mensajes de error de Identity. Lo inyecta el contenedor y más adelante lo traduciremos al español.
- Los métodos de roles reciben el **nombre normalizado** (`EDITOR`), porque `UserManager` lo normaliza antes de llamar al store.

```csharp
using CMS.Domain.Entities;
using CMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace CMS.Infrastructure.Identity;

public sealed class UsuarioStore :
    BaseRepository,
    IUserPasswordStore<Usuario>,
    IUserEmailStore<Usuario>,
    IUserSecurityStampStore<Usuario>,
    IUserLockoutStore<Usuario>,
    IUserRoleStore<Usuario>
{
    private readonly IdentityErrorDescriber _errores;

    public UsuarioStore(DbSession session, IdentityErrorDescriber errores) : base(session)
    {
        _errores = errores;
    }

    // ---------- IUserStore: crear, actualizar, eliminar y buscar ----------

    public async Task<IdentityResult> CreateAsync(Usuario user, CancellationToken ct)
    {
        user.ConcurrencyStamp ??= Guid.NewGuid().ToString();

        user.Id = await ExecuteScalarAsync<int>("seg.usp_Usuario_Insertar", new
        {
            user.NombreUsuario,
            user.NombreUsuarioNormalizado,
            user.Correo,
            user.CorreoNormalizado,
            user.CorreoConfirmado,
            user.NombreCompleto,
            user.PasswordHash,
            user.SecurityStamp,
            user.ConcurrencyStamp,
            user.BloqueoHabilitado,
            user.FinBloqueo,
            user.IntentosFallidos,
            user.CreadoPor
        }, ct);

        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(Usuario user, CancellationToken ct)
    {
        var sello = Guid.NewGuid().ToString();

        var filas = await ExecuteScalarAsync<int>("seg.usp_Usuario_Actualizar", new
        {
            user.Id,
            user.NombreUsuario,
            user.NombreUsuarioNormalizado,
            user.Correo,
            user.CorreoNormalizado,
            user.CorreoConfirmado,
            user.NombreCompleto,
            user.PasswordHash,
            user.SecurityStamp,
            ConcurrencyStampActual = user.ConcurrencyStamp,
            ConcurrencyStampNuevo = sello,
            user.BloqueoHabilitado,
            user.FinBloqueo,
            user.IntentosFallidos,
            user.ModificadoPor
        }, ct);

        if (filas == 0)
            return IdentityResult.Failed(_errores.ConcurrencyFailure());

        user.ConcurrencyStamp = sello;
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(Usuario user, CancellationToken ct)
    {
        await ExecuteScalarAsync<int>("seg.usp_Usuario_CambiarEstado",
            new { user.Id, Activo = false, user.ModificadoPor }, ct);

        user.Activo = false;
        return IdentityResult.Success;
    }

    public Task<Usuario?> FindByIdAsync(string userId, CancellationToken ct) =>
        int.TryParse(userId, out var id)
            ? QuerySingleOrDefaultAsync<Usuario>("seg.usp_Usuario_ObtenerPorId", new { Id = id }, ct)
            : Task.FromResult<Usuario?>(null);

    public Task<Usuario?> FindByNameAsync(string normalizedUserName, CancellationToken ct) =>
        QuerySingleOrDefaultAsync<Usuario>("seg.usp_Usuario_ObtenerPorNombreUsuario",
            new { NombreUsuarioNormalizado = normalizedUserName }, ct);

    public Task<string> GetUserIdAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.Id.ToString());

    public Task<string?> GetUserNameAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.NombreUsuario);

    public Task SetUserNameAsync(Usuario user, string? userName, CancellationToken ct)
    {
        user.NombreUsuario = userName ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.NombreUsuarioNormalizado);

    public Task SetNormalizedUserNameAsync(Usuario user, string? normalizedName, CancellationToken ct)
    {
        user.NombreUsuarioNormalizado = normalizedName ?? string.Empty;
        return Task.CompletedTask;
    }

    // ---------- IUserPasswordStore ----------

    public Task SetPasswordHashAsync(Usuario user, string? passwordHash, CancellationToken ct)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.PasswordHash);

    public Task<bool> HasPasswordAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.PasswordHash is not null);

    // ---------- IUserEmailStore ----------

    public Task SetEmailAsync(Usuario user, string? email, CancellationToken ct)
    {
        user.Correo = email ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<string?> GetEmailAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.Correo);

    public Task<bool> GetEmailConfirmedAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.CorreoConfirmado);

    public Task SetEmailConfirmedAsync(Usuario user, bool confirmed, CancellationToken ct)
    {
        user.CorreoConfirmado = confirmed;
        return Task.CompletedTask;
    }

    public Task<Usuario?> FindByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        QuerySingleOrDefaultAsync<Usuario>("seg.usp_Usuario_ObtenerPorCorreo",
            new { CorreoNormalizado = normalizedEmail }, ct);

    public Task<string?> GetNormalizedEmailAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.CorreoNormalizado);

    public Task SetNormalizedEmailAsync(Usuario user, string? normalizedEmail, CancellationToken ct)
    {
        user.CorreoNormalizado = normalizedEmail ?? string.Empty;
        return Task.CompletedTask;
    }

    // ---------- IUserSecurityStampStore ----------

    public Task SetSecurityStampAsync(Usuario user, string stamp, CancellationToken ct)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.SecurityStamp);

    // ---------- IUserLockoutStore ----------

    public Task<DateTimeOffset?> GetLockoutEndDateAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.FinBloqueo);

    public Task SetLockoutEndDateAsync(Usuario user, DateTimeOffset? lockoutEnd, CancellationToken ct)
    {
        user.FinBloqueo = lockoutEnd;
        return Task.CompletedTask;
    }

    public Task<int> IncrementAccessFailedCountAsync(Usuario user, CancellationToken ct)
    {
        user.IntentosFallidos++;
        return Task.FromResult(user.IntentosFallidos);
    }

    public Task ResetAccessFailedCountAsync(Usuario user, CancellationToken ct)
    {
        user.IntentosFallidos = 0;
        return Task.CompletedTask;
    }

    public Task<int> GetAccessFailedCountAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.IntentosFallidos);

    public Task<bool> GetLockoutEnabledAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.BloqueoHabilitado);

    public Task SetLockoutEnabledAsync(Usuario user, bool enabled, CancellationToken ct)
    {
        user.BloqueoHabilitado = enabled;
        return Task.CompletedTask;
    }

    // ---------- IUserRoleStore ----------

    public Task AddToRoleAsync(Usuario user, string normalizedRoleName, CancellationToken ct) =>
        ExecuteScalarAsync<int>("seg.usp_UsuarioRol_Agregar",
            new { UsuarioId = user.Id, RolNombreNormalizado = normalizedRoleName }, ct);

    public Task RemoveFromRoleAsync(Usuario user, string normalizedRoleName, CancellationToken ct) =>
        ExecuteScalarAsync<int>("seg.usp_UsuarioRol_Quitar",
            new { UsuarioId = user.Id, RolNombreNormalizado = normalizedRoleName }, ct);

    public async Task<IList<string>> GetRolesAsync(Usuario user, CancellationToken ct)
    {
        var roles = await QueryAsync<string>("seg.usp_UsuarioRol_ListarRoles",
            new { UsuarioId = user.Id }, ct);
        return roles.ToList();
    }

    public Task<bool> IsInRoleAsync(Usuario user, string normalizedRoleName, CancellationToken ct) =>
        ExecuteScalarAsync<bool>("seg.usp_UsuarioRol_Existe",
            new { UsuarioId = user.Id, RolNombreNormalizado = normalizedRoleName }, ct);

    public async Task<IList<Usuario>> GetUsersInRoleAsync(string normalizedRoleName, CancellationToken ct)
    {
        var usuarios = await QueryAsync<Usuario>("seg.usp_UsuarioRol_ListarUsuarios",
            new { RolNombreNormalizado = normalizedRoleName }, ct);
        return usuarios.ToList();
    }

    public void Dispose()
    {
        // La conexión la cierra DbSession al terminar la petición.
    }
}
```

## 10.6 Infrastructure: `Identity/RolStore.cs`

Misma idea, más corta:

```csharp
using CMS.Domain.Entities;
using CMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace CMS.Infrastructure.Identity;

public sealed class RolStore : BaseRepository, IRoleStore<Rol>
{
    private readonly IdentityErrorDescriber _errores;

    public RolStore(DbSession session, IdentityErrorDescriber errores) : base(session)
    {
        _errores = errores;
    }

    public async Task<IdentityResult> CreateAsync(Rol role, CancellationToken ct)
    {
        role.ConcurrencyStamp ??= Guid.NewGuid().ToString();

        role.Id = await ExecuteScalarAsync<int>("seg.usp_Rol_Insertar", new
        {
            role.Nombre,
            role.NombreNormalizado,
            role.Descripcion,
            role.ConcurrencyStamp,
            role.CreadoPor
        }, ct);

        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(Rol role, CancellationToken ct)
    {
        var sello = Guid.NewGuid().ToString();

        var filas = await ExecuteScalarAsync<int>("seg.usp_Rol_Actualizar", new
        {
            role.Id,
            role.Nombre,
            role.NombreNormalizado,
            role.Descripcion,
            ConcurrencyStampActual = role.ConcurrencyStamp,
            ConcurrencyStampNuevo = sello,
            role.ModificadoPor
        }, ct);

        if (filas == 0)
            return IdentityResult.Failed(_errores.ConcurrencyFailure());

        role.ConcurrencyStamp = sello;
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(Rol role, CancellationToken ct)
    {
        await ExecuteScalarAsync<int>("seg.usp_Rol_CambiarEstado",
            new { role.Id, Activo = false, role.ModificadoPor }, ct);

        role.Activo = false;
        return IdentityResult.Success;
    }

    public Task<Rol?> FindByIdAsync(string roleId, CancellationToken ct) =>
        int.TryParse(roleId, out var id)
            ? QuerySingleOrDefaultAsync<Rol>("seg.usp_Rol_ObtenerPorId", new { Id = id }, ct)
            : Task.FromResult<Rol?>(null);

    public Task<Rol?> FindByNameAsync(string normalizedRoleName, CancellationToken ct) =>
        QuerySingleOrDefaultAsync<Rol>("seg.usp_Rol_ObtenerPorNombre",
            new { NombreNormalizado = normalizedRoleName }, ct);

    public Task<string> GetRoleIdAsync(Rol role, CancellationToken ct) =>
        Task.FromResult(role.Id.ToString());

    public Task<string?> GetRoleNameAsync(Rol role, CancellationToken ct) =>
        Task.FromResult<string?>(role.Nombre);

    public Task SetRoleNameAsync(Rol role, string? roleName, CancellationToken ct)
    {
        role.Nombre = roleName ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedRoleNameAsync(Rol role, CancellationToken ct) =>
        Task.FromResult<string?>(role.NombreNormalizado);

    public Task SetNormalizedRoleNameAsync(Rol role, string? normalizedName, CancellationToken ct)
    {
        role.NombreNormalizado = normalizedName ?? string.Empty;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }
}
```

## 10.7 Web: registrar Identity en `Program.cs`

Agregar los `using` al inicio:

```csharp
using CMS.Domain.Entities;
using CMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
```

Y después de `AddInfrastructure(connectionString);`:

```csharp
builder.Services
    .AddIdentity<Usuario, Rol>(opciones =>
    {
        opciones.Password.RequiredLength = 8;
        opciones.Password.RequireNonAlphanumeric = false;
        opciones.User.RequireUniqueEmail = true;
        opciones.Lockout.MaxFailedAccessAttempts = 5;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddUserStore<UsuarioStore>()
    .AddRoleStore<RolStore>()
    .AddDefaultTokenProviders();
```

- `AddIdentity<Usuario, Rol>` registra `UserManager`, `RoleManager`, `SignInManager` y la cookie de sesión.
- `AddUserStore` y `AddRoleStore` le dicen a Identity que use **nuestros** stores.
- `AddDefaultTokenProviders` habilita los tokens para restablecer la contraseña o confirmar el correo.
- Opciones de contraseña: mínimo 8 caracteres, con mayúscula, minúscula y número (los valores por defecto de Identity), pero sin exigir símbolos. Con 5 intentos fallidos, la cuenta se bloquea 15 minutos. El correo no puede repetirse.

## 10.8 Verificación y commit

1. Compilar la solución: 0 errores y 0 advertencias. Ejecutar las pruebas: deben seguir pasando las 20.
2. Ejecutar la aplicación: el panel debe abrir igual que antes. Todavía nada usa Identity; el login llega en la parte 2.4.
3. Commit: `Agrega entidades Usuario y Rol con stores de Identity en Dapper`.

## 10.9 Revisión del commit de la parte 2.3

"Agrega entidades Usuario y Rol con stores de Identity en Dapper" compila con 0 errores y pasan las 20 pruebas. Los stores son idénticos al manual. Hay un ajuste importante:

**El paquete quedó en la versión 11.0.1.** `CMS.Infrastructure.csproj` tiene `Microsoft.Extensions.Identity.Core` **11.0.1**, que es de .NET 11. Compila, pero al publicar se copia esa DLL junto a la aplicación y reemplaza a la versión 10 que trae ASP.NET Core 10. Así se mezclan dos versiones de Identity, y eso puede producir errores raros en tiempo de ejecución. Para corregirlo, en **Administrar paquetes NuGet** de `CMS.Infrastructure` se elige la versión **10.0.16** y se pulsa **Actualizar** (que en este caso baja la versión). Otra forma es editar el `.csproj`:

```xml
<PackageReference Include="Microsoft.Extensions.Identity.Core" Version="10.0.16" />
```

**Observación menor:** en `Usuario.cs` falta `= true` en `BloqueoHabilitado`. No afecta, porque `UserManager.CreateAsync` activa el bloqueo en los usuarios nuevos (`Lockout.AllowedForNewUsers` es `true` por defecto), pero conviene dejarlo igual al manual.

# 11. Parte 2.4: login, logout y administrador inicial

## 11.1 Qué vamos a construir

![Pantalla de inicio de sesión](img/login.png)

- Una pantalla de **inicio de sesión** con el estilo de AdminLTE, que acepta usuario **o** correo.
- **Todo el panel protegido**: sin sesión, cualquier página redirige al login y, después de entrar, vuelve a la página que se pidió.
- **Cerrar sesión** desde el menú del usuario en la barra superior.
- El **primer administrador**, creado automáticamente al arrancar, con la contraseña guardada fuera del repositorio.

## 11.2 Corrección previa: `DbSession` también debe ser `IDisposable`

Al probar esta parte apareció un error al arrancar:

> `'DbSession' type only implements IAsyncDisposable. Use DisposeAsync to dispose the container.`

Cuando algo libera los servicios de forma **síncrona** (`Dispose()` en vez de `DisposeAsync()`), el contenedor no sabe cerrar una clase que solo implementa `IAsyncDisposable`. Lo correcto es implementar las dos interfaces. En `CMS.Infrastructure/Persistence/DbSession.cs`:

```csharp
public sealed class DbSession : IDisposable, IAsyncDisposable
```

y agregar, antes de `DisposeAsync`:

```csharp
public void Dispose()
{
    Transaction?.Dispose();
    _connection?.Dispose();
}
```

## 11.3 Modelo del formulario: `Models/Cuenta/LoginViewModel.cs`

```csharp
using System.ComponentModel.DataAnnotations;

namespace CMS.Web.Models.Cuenta;

public class LoginViewModel
{
    [Required(ErrorMessage = "Ingrese su usuario o correo.")]
    [Display(Name = "Usuario o correo")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese su contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = string.Empty;

    [Display(Name = "Recordarme")]
    public bool Recordarme { get; set; }
}
```

**¿Por qué DataAnnotations y no FluentValidation?** Este modelo pertenece solo a la pantalla de login, en la capa Web, y no lleva reglas de negocio. Con `[Required]`, ASP.NET valida tanto en el navegador (jQuery Validation, sin ir al servidor) como en el servidor. Las reglas del negocio, como las del sitio o el usuario, siguen en Application con FluentValidation.

## 11.4 `Controllers/CuentaController.cs`

```csharp
using CMS.Domain.Entities;
using CMS.Web.Models.Cuenta;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Web.Controllers;

public class CuentaController : Controller
{
    private const string CredencialesInvalidas = "Usuario o contraseña incorrectos.";

    private readonly UserManager<Usuario> _userManager;
    private readonly SignInManager<Usuario> _signInManager;

    public CuentaController(UserManager<Usuario> userManager, SignInManager<Usuario> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel modelo, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(modelo);

        var usuario = await _userManager.FindByNameAsync(modelo.Usuario)
                      ?? await _userManager.FindByEmailAsync(modelo.Usuario);

        if (usuario is null || !usuario.Activo)
        {
            ModelState.AddModelError(string.Empty, CredencialesInvalidas);
            return View(modelo);
        }

        var resultado = await _signInManager.PasswordSignInAsync(
            usuario, modelo.Contrasena, modelo.Recordarme, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            if (Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, resultado.IsLockedOut
            ? "La cuenta está bloqueada por demasiados intentos fallidos. Intente de nuevo en 15 minutos."
            : CredencialesInvalidas);

        return View(modelo);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccesoDenegado() => View();
}
```

- **Mismo mensaje para todo error de credenciales.** Si el usuario no existe, está inactivo o la contraseña es incorrecta, el mensaje es igual. Así nadie puede averiguar qué usuarios existen probando nombres.
- **`lockoutOnFailure: true`** cuenta los intentos fallidos. Al quinto, la cuenta se bloquea 15 minutos (opciones de la sección 10.7).
- **`Url.IsLocalUrl(returnUrl)`** evita la *redirección abierta*: un atacante podría enviar un enlace `…/Cuenta/Login?returnUrl=https://sitio-falso.com` para llevar a la víctima a otra web después de iniciar sesión. Solo se aceptan direcciones del propio sitio.
- `[AllowAnonymous]` marca las acciones que se pueden usar sin sesión. `Logout` no lo tiene: solo puede cerrar sesión quien la tiene abierta.

## 11.5 Layout del login: `Views/Shared/_LayoutLogin.cshtml`

La pantalla de login no lleva menú ni barra superior, así que usa su propio layout:

```html
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>@ViewData["Title"] | CMS</title>

    <link rel="stylesheet" href="~/lib/bootstrap-icons/font/bootstrap-icons.min.css" />
    <link rel="stylesheet" href="~/lib/admin-lte/dist/css/adminlte.min.css" />
    <link rel="stylesheet" href="~/css/site.css" asp-append-version="true" />
</head>
<body class="login-page bg-body-secondary">
    <main class="login-box">
        <h1 class="login-logo">
            <i class="bi bi-layers-half me-1"></i><b>CMS</b>
        </h1>
        @RenderBody()
    </main>

    <script src="~/lib/jquery/dist/jquery.min.js"></script>
    <script src="~/lib/bootstrap/dist/js/bootstrap.bundle.min.js"></script>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

## 11.6 `Views/Cuenta/Login.cshtml`

```html
@model CMS.Web.Models.Cuenta.LoginViewModel
@{
    ViewData["Title"] = "Iniciar sesión";
    Layout = "_LayoutLogin";
}

<div class="card">
    <div class="card-body login-card-body">
        <p class="login-box-msg">Inicie sesión para continuar</p>

        <form asp-action="Login" asp-route-returnUrl="@ViewData["ReturnUrl"]" method="post">
            <div asp-validation-summary="ModelOnly" class="alert alert-danger py-2" role="alert"></div>

            <label asp-for="Usuario" class="visually-hidden"></label>
            <div class="input-group mb-1">
                <input asp-for="Usuario" class="form-control" placeholder="Usuario o correo" autocomplete="username" autofocus />
                <div class="input-group-text"><span class="bi bi-person"></span></div>
            </div>
            <span asp-validation-for="Usuario" class="text-danger small d-block mb-2"></span>

            <label asp-for="Contrasena" class="visually-hidden"></label>
            <div class="input-group mb-1">
                <input asp-for="Contrasena" class="form-control" placeholder="Contraseña" autocomplete="current-password" />
                <div class="input-group-text"><span class="bi bi-lock-fill"></span></div>
            </div>
            <span asp-validation-for="Contrasena" class="text-danger small d-block mb-2"></span>

            <div class="row align-items-center">
                <div class="col-7">
                    <div class="form-check">
                        <input asp-for="Recordarme" class="form-check-input" />
                        <label asp-for="Recordarme" class="form-check-label"></label>
                    </div>
                </div>
                <div class="col-5 d-grid">
                    <button type="submit" class="btn btn-primary">Ingresar</button>
                </div>
            </div>
        </form>
    </div>
</div>

@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

- `asp-validation-summary="ModelOnly"` muestra los errores generales, como "Usuario o contraseña incorrectos".
- `asp-validation-for` muestra el error de cada campo.
- `_ValidationScriptsPartial` (incluida en la plantilla) carga jQuery Validation para validar en el navegador.
- `autocomplete="username"` y `autocomplete="current-password"` ayudan a los gestores de contraseñas.

## 11.7 `Views/Cuenta/AccesoDenegado.cshtml`

Se muestra cuando alguien con sesión intenta entrar a algo que su rol no permite. Lo usaremos en la parte 2.5.

```html
@{
    ViewData["Title"] = "Acceso denegado";
}

<div class="card card-outline card-danger">
    <div class="card-body text-center py-5">
        <i class="bi bi-shield-x text-danger display-4"></i>
        <h3 class="mt-3">No tiene permiso para ver esta página</h3>
        <p class="text-secondary">Si cree que es un error, contacte al administrador del sistema.</p>
        <a asp-controller="Home" asp-action="Index" class="btn btn-primary">Volver al inicio</a>
    </div>
</div>
```

## 11.8 Menú del usuario en `Views/Shared/_Navbar.cshtml`

Reemplazar el `<li>` que dice "Invitado" por:

```html
<li class="nav-item dropdown">
    <a class="nav-link dropdown-toggle" href="#" data-bs-toggle="dropdown" aria-expanded="false">
        <i class="bi bi-person-circle me-1"></i> @User.Identity?.Name
    </a>
    <ul class="dropdown-menu dropdown-menu-end">
        <li>
            <form asp-controller="Cuenta" asp-action="Logout" method="post">
                <button type="submit" class="dropdown-item">
                    <i class="bi bi-box-arrow-right me-2"></i> Cerrar sesión
                </button>
            </form>
        </li>
    </ul>
</li>
```

**El logout es un formulario POST, no un enlace.** Un enlace GET podría dispararse desde otra web (por ejemplo, con una imagen cuyo `src` apunte a `/Cuenta/Logout`) y cerrar la sesión sin que el usuario lo pida. El tag helper `<form>` agrega solo el **token antifalsificación**.

## 11.9 El administrador inicial: `Seguridad/InicializadorSeguridad.cs`

```csharp
using CMS.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CMS.Web.Seguridad;

public static class InicializadorSeguridad
{
    public const string RolAdministrador = "Administrador";

    public static async Task CrearAdministradorAsync(IServiceProvider servicios)
    {
        await using var scope = servicios.CreateAsyncScope();
        var proveedor = scope.ServiceProvider;

        var configuracion = proveedor.GetRequiredService<IConfiguration>();
        var logger = proveedor.GetRequiredService<ILogger<Program>>();
        var userManager = proveedor.GetRequiredService<UserManager<Usuario>>();

        var seccion = configuracion.GetSection("AdministradorInicial");
        var nombreUsuario = seccion["NombreUsuario"];
        var contrasena = seccion["Contrasena"];

        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(contrasena))
        {
            logger.LogWarning("No se configuró 'AdministradorInicial'. No se creará el administrador.");
            return;
        }

        if (await userManager.FindByNameAsync(nombreUsuario) is not null)
            return;

        var administrador = new Usuario
        {
            NombreUsuario = nombreUsuario,
            Correo = seccion["Correo"] ?? string.Empty,
            NombreCompleto = seccion["NombreCompleto"] ?? "Administrador",
            CorreoConfirmado = true,
            CreadoPor = "sistema"
        };

        var resultado = await userManager.CreateAsync(administrador, contrasena);
        if (!resultado.Succeeded)
        {
            logger.LogError("No se pudo crear el administrador: {Errores}",
                string.Join(" ", resultado.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(administrador, RolAdministrador);
        logger.LogInformation("Administrador '{Usuario}' creado.", nombreUsuario);
    }
}
```

- Si el administrador ya existe, no hace nada. Se puede ejecutar en cada arranque.
- `CreateAsync(usuario, contraseña)` aplica las reglas de contraseña, genera el hash y el `SecurityStamp`, y llama a nuestro `UsuarioStore`.
- **`CreateAsyncScope` con `await using`**: los servicios *scoped*, como `DbSession`, solo existen dentro de un *scope*. En una petición web el scope lo crea ASP.NET; al arrancar hay que crearlo a mano, y liberarlo de forma asíncrona.

## 11.10 Configuración y User Secrets

En `appsettings.json`, agregar la sección **sin la contraseña**:

```json
"AdministradorInicial": {
  "NombreUsuario": "admin",
  "Correo": "admin@cms.local",
  "NombreCompleto": "Administrador del sistema"
},
```

**La contraseña nunca va en el repositorio.** Para desarrollo se usa **User Secrets**, un archivo `secrets.json` que vive en el perfil de Windows (`%APPDATA%\Microsoft\UserSecrets\…`), fuera de la carpeta del proyecto:

1. Clic derecho en `CMS.Web` > **Administrar secretos de usuario**.
2. Escribir una contraseña propia que cumpla las reglas: 8 caracteres o más, con mayúscula, minúscula y número.

```json
{
  "AdministradorInicial": {
    "Contrasena": "UnaContraseñaSegura2026"
  }
}
```

En desarrollo, ASP.NET combina `appsettings.json` con los secretos, así que `AdministradorInicial:Contrasena` queda disponible para la configuración. Visual Studio agrega un `<UserSecretsId>` al `.csproj`: eso **sí** se sube, porque es solo un identificador.

## 11.11 `Program.cs` completo

```csharp
using CMS.Application;
using CMS.Domain.Entities;
using CMS.Infrastructure;
using CMS.Infrastructure.Identity;
using CMS.Web.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(opciones =>
{
    // Todo el panel exige sesión iniciada, salvo lo marcado con [AllowAnonymous].
    opciones.Filters.Add(new AuthorizeFilter());
    // Todo POST debe traer el token antifalsificación.
    opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var connectionString = builder.Configuration.GetConnectionString("CmsDb")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'CmsDb'.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

builder.Services
    .AddIdentity<Usuario, Rol>(opciones =>
    {
        opciones.Password.RequiredLength = 8;
        opciones.Password.RequireNonAlphanumeric = false;
        opciones.User.RequireUniqueEmail = true;
        opciones.Lockout.MaxFailedAccessAttempts = 5;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddUserStore<UsuarioStore>()
    .AddRoleStore<RolStore>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Cuenta/Login";
    opciones.LogoutPath = "/Cuenta/Logout";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    opciones.Cookie.Name = "CMS.Sesion";
    opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
    opciones.SlidingExpiration = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await InicializadorSeguridad.CrearAdministradorAsync(app.Services);

app.Run();
```

Lo nuevo:

- **`AuthorizeFilter` global:** todas las acciones exigen sesión, salvo las marcadas con `[AllowAnonymous]`. Es más seguro que recordar poner `[Authorize]` en cada controlador nuevo.
- **`AutoValidateAntiforgeryTokenAttribute` global:** todo POST, PUT o DELETE debe traer el token antifalsificación. Protege contra CSRF, es decir, que otra web envíe formularios en nombre del usuario.
- **`ConfigureApplicationCookie`:** rutas propias en español, nombre de la cookie y una sesión de 8 horas que se renueva con la actividad (`SlidingExpiration`).
- **`UseAuthentication()` antes de `UseAuthorization()`:** primero se identifica al usuario leyendo la cookie, y después se decide si puede entrar. El orden importa.
- **`await InicializadorSeguridad.CrearAdministradorAsync(...)`** antes de `app.Run()`.

En `HomeController`, agregar `[AllowAnonymous]` a la acción `Error` (con `using Microsoft.AspNetCore.Authorization;`): si falla algo, la página de error tiene que poder mostrarse aunque no haya sesión.

## 11.12 Verificación

1. Ejecutar (`F5`). En **Salida** debe aparecer `Administrador 'admin' creado.` la primera vez.
2. El navegador abre el login (fue redirigido desde `/`). Entrar con `admin` y la contraseña de los secretos: aparece el panel, con **admin** en la barra superior.
3. **Cerrar sesión** desde el menú: vuelve al login.
4. Probar el bloqueo: 5 contraseñas incorrectas seguidas deben mostrar el mensaje de cuenta bloqueada. En SQL:

```sql
SELECT NombreUsuario, IntentosFallidos, FinBloqueo FROM seg.Usuario;
EXEC seg.usp_UsuarioRol_ListarRoles @UsuarioId = 1;   -- Administrador
```

Para desbloquear antes de los 15 minutos durante las pruebas:

```sql
UPDATE seg.Usuario SET FinBloqueo = NULL, IntentosFallidos = 0 WHERE NombreUsuario = N'admin';
```

5. Commit: `Agrega inicio y cierre de sesión con administrador inicial`. Antes, revisar que **no** se suba ningún archivo con la contraseña.

Siguiente parte (2.5): CRUD de usuarios con DataTables, Mapster, FluentValidation y SweetAlert2.
