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