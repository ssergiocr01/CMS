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

-- Roles iniciales
IF NOT EXISTS (SELECT 1 FROM [seg].[Rol] WHERE [NombreNormalizado] = N'ADMINISTRADOR')
    INSERT INTO [seg].[Rol] ([Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp], [CreadoPor])
    VALUES (N'Administrador', N'ADMINISTRADOR', N'Acceso total al sistema', CONVERT(NVARCHAR(100), NEWID()), N'sistema');

IF NOT EXISTS (SELECT 1 FROM [seg].[Rol] WHERE [NombreNormalizado] = N'EDITOR')
    INSERT INTO [seg].[Rol] ([Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp], [CreadoPor])
    VALUES (N'Editor', N'EDITOR', N'Crea y publica contenido', CONVERT(NVARCHAR(100), NEWID()), N'sistema');