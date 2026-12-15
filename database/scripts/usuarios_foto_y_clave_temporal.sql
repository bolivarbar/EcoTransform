-- Agrega a seguridad.Usuarios las columnas de datos personales,
-- clave temporal y foto de perfil que usa la API de EcoTransform.
-- Es repetible: no falla si las columnas o el índice ya existen.
-- Ejecutar en la base EcoTransformDB_Diseno.

USE EcoTransformDB_Diseno;
GO

IF COL_LENGTH('seguridad.Usuarios', 'Apellidos') IS NULL
    ALTER TABLE seguridad.Usuarios ADD Apellidos nvarchar(100) NULL;
GO
IF COL_LENGTH('seguridad.Usuarios', 'TipoIdentificacion') IS NULL
    ALTER TABLE seguridad.Usuarios ADD TipoIdentificacion nvarchar(10) NULL;
GO
IF COL_LENGTH('seguridad.Usuarios', 'NumeroIdentificacion') IS NULL
    ALTER TABLE seguridad.Usuarios ADD NumeroIdentificacion nvarchar(13) NULL;
GO
IF COL_LENGTH('seguridad.Usuarios', 'Direccion') IS NULL
    ALTER TABLE seguridad.Usuarios ADD Direccion nvarchar(200) NULL;
GO
IF COL_LENGTH('seguridad.Usuarios', 'Telefono') IS NULL
    ALTER TABLE seguridad.Usuarios ADD Telefono nvarchar(10) NULL;
GO
IF COL_LENGTH('seguridad.Usuarios', 'DebeCambiarContrasena') IS NULL
    ALTER TABLE seguridad.Usuarios ADD DebeCambiarContrasena bit NOT NULL
        CONSTRAINT DF_Usuarios_DebeCambiarContrasena DEFAULT (0);
GO
IF COL_LENGTH('seguridad.Usuarios', 'FotoPerfil') IS NULL
    ALTER TABLE seguridad.Usuarios ADD FotoPerfil nvarchar(max) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'UX_Usuarios_NumeroIdentificacion'
                 AND object_id = OBJECT_ID('seguridad.Usuarios'))
    CREATE UNIQUE INDEX UX_Usuarios_NumeroIdentificacion
        ON seguridad.Usuarios (NumeroIdentificacion)
        WHERE NumeroIdentificacion IS NOT NULL;
GO
