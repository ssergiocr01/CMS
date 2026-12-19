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