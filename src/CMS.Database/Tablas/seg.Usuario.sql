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