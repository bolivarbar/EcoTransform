/*
  EcoTransform: ajustes sobre la base EcoTransformDB_Diseno.
  Requisito: la base y sus tablas ya deben estar creadas.
  Se puede ejecutar varias veces: no borra ni duplica datos.
*/
USE EcoTransformDB_Diseno;
GO

-- Fecha de registro del proveedor
IF COL_LENGTH('abastecimiento.Proveedores', 'FechaRegistro') IS NULL
    ALTER TABLE abastecimiento.Proveedores
        ADD FechaRegistro DATETIME2 NOT NULL
        CONSTRAINT DF_Proveedores_FechaRegistro DEFAULT SYSUTCDATETIME();
GO

-- Bloqueo de cuenta por intentos fallidos
IF COL_LENGTH('seguridad.Usuarios', 'IntentosFallidos') IS NULL
    ALTER TABLE seguridad.Usuarios
        ADD IntentosFallidos INT NOT NULL
        CONSTRAINT DF_Usuarios_IntentosFallidos DEFAULT 0;
GO

IF COL_LENGTH('seguridad.Usuarios', 'BloqueadoHasta') IS NULL
    ALTER TABLE seguridad.Usuarios
        ADD BloqueadoHasta DATETIME2 NULL;
GO

-- Intentos del código de recuperación de contraseña
IF COL_LENGTH('seguridad.TokensRecuperacion', 'Intentos') IS NULL
    ALTER TABLE seguridad.TokensRecuperacion
        ADD Intentos INT NOT NULL
        CONSTRAINT DF_TokensRecuperacion_Intentos DEFAULT 0;
GO

-- Roles del sistema
SET IDENTITY_INSERT seguridad.Roles ON;

INSERT INTO seguridad.Roles (Id, Codigo, Nombre, Activo)
SELECT v.Id, v.Codigo, v.Nombre, 1
FROM (VALUES
    (1, N'ADM', N'Administrador'),
    (2, N'REC', N'Recepción'),
    (3, N'ING', N'Analista de procesos'),
    (4, N'GES', N'Gestor ambiental/calidad'),
    (5, N'CLI', N'Cliente/aliado')
) AS v (Id, Codigo, Nombre)
WHERE NOT EXISTS (SELECT 1 FROM seguridad.Roles r WHERE r.Codigo = v.Codigo);

SET IDENTITY_INSERT seguridad.Roles OFF;
GO

-- Rutas de proceso
SET IDENTITY_INSERT catalogo.RutasProceso ON;

INSERT INTO catalogo.RutasProceso (Id, Codigo, Nombre, Descripcion, Activo)
SELECT v.Id, v.Codigo, v.Nombre, v.Descripcion, 1
FROM (VALUES
    (1, N'PLASTICO', N'Plástico', N'Clasificación, lavado, trituración y moldeo.'),
    (2, N'CAUCHO', N'Caucho', N'Trituración, separación de acero y fibras, prensado y curado.'),
    (3, N'ORGANICO', N'Orgánico', N'Mezcla, compostaje por etapas, humedad y aireación.')
) AS v (Id, Codigo, Nombre, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM catalogo.RutasProceso p WHERE p.Codigo = v.Codigo);

SET IDENTITY_INSERT catalogo.RutasProceso OFF;
GO