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