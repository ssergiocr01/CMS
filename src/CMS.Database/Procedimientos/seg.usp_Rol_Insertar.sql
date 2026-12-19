CREATE PROCEDURE [seg].[usp_Rol_Insertar]
 @Nombre NVARCHAR (256),
 @NombreNormalizado NVARCHAR (256),
 @Descripcion NVARCHAR (500) = NULL,
 @ConcurrencyStamp NVARCHAR (100) = NULL,
 @CreadoPor NVARCHAR (256) = NULL
AS
BEGIN
 SET NOCOUNT ON;
 INSERT INTO [seg].[Rol] ([Nombre], [NombreNormalizado], [Descripcion],
[ConcurrencyStamp], [CreadoPor])
 VALUES (@Nombre, @NombreNormalizado, @Descripcion, @ConcurrencyStamp, @CreadoPor);
 SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Id];
END