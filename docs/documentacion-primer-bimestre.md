# EcoTransform SOA - Documentación del primer bimestre

## 1. Descripción

Plataforma de economía circular para registrar material reciclable (plástico, caucho y
residuos orgánicos) y, en los siguientes bimestres, simular su transformación en productos.

## 2. Requisitos iniciales

### Funcionales implementados

| Código | Requisito |
|---|---|
| RF01 | Iniciar y cerrar sesión con correo y contraseña |
| RF02 | Restringir pantallas y operaciones según el rol |
| RF03 | Listar, crear y desactivar usuarios |
| RF04 | Listar, crear, editar y desactivar proveedores |
| RF05 | Listar, crear, editar y desactivar tipos de material |
| RF06 | Registrar lotes y consultarlos por estado |
| RF07 | Clasificar lotes como aceptados o rechazados |
| RF08 | Listar, crear, editar y desactivar productos |

### No funcionales

| Código | Requisito |
|---|---|
| RNF01 | Las contraseñas se almacenan como hash |
| RNF02 | La API se protege con tokens JWT con fecha de expiración |
| RNF03 | La API REST se documenta con OpenAPI y Swagger UI |
| RNF04 | Las bajas son lógicas para conservar el historial |

### Pendiente para etapas posteriores

- Inventario, movimientos y recetas (diseñados en `modelo-inventario-recetas.md`).
- Simuladores, costos, órdenes, optimizador, comparación de escenarios e informes.
- Organizaciones, perfil propio y recuperación de acceso.
- Contactos, comprobantes de entrega, origen y evidencia de los lotes.
- Acceso del rol CLI a registros propios.
- Habilitación (ADM) y validación (GES) de productos.

## 3. Arquitectura

```mermaid
flowchart LR
    A[Angular 22<br/>localhost:4200] -- HTTP/JSON + JWT --> B[ASP.NET Core 10 Web API<br/>localhost:5069]
    B -- Entity Framework Core 10 --> C[(SQL Server<br/>EcoTransformDB)]
```

| Capa | Tecnología | Responsabilidad |
|---|---|---|
| Presentación | Angular 22, componentes standalone | Pantallas, guardas de rutas e interceptor |
| Servicios | ASP.NET Core Web API (.NET 10) | Controladores REST, validaciones y permisos |
| Datos | Entity Framework Core y SQL Server | Persistencia y migraciones |

### Convenciones REST

- Recursos bajo `/api/`, con intercambio de datos en JSON.
- GET consulta, POST crea, PUT actualiza y DELETE desactiva.
- Códigos de error: 400 datos inválidos, 401 sin sesión, 403 sin permiso,
  404 no encontrado y 409 conflicto.

## 4. Modelo de datos

```mermaid
erDiagram
    Proveedor ||--o{ Lote : entrega
    TipoMaterial ||--o{ Lote : clasifica
    Usuario |o--o{ Lote : registra
```

| Entidad | Campos principales |
|---|---|
| Proveedor | Id, Nombre, Identificacion, Telefono, Correo, Direccion, Activo, FechaRegistro |
| TipoMaterial | Id, Nombre, Ruta, Descripcion, PurezaMinima, ContaminacionMaxima, Activo |
| Lote | Id, Codigo, ProveedorId, TipoMaterialId, FechaRecepcion, PesoKg, PurezaMedida, ContaminacionMedida, Estado, Observaciones, RegistradoPorId |
| Producto | Id, Nombre, Ruta, Categoria, Unidad, PesoUnitarioKg, Descripcion, Activo |
| Usuario | Id, Nombre, Correo, ContrasenaHash, Rol, Activo, FechaRegistro |

Valores fijos:

- Ruta de material: Plástico=1, Caucho=2, Orgánico=3.
- Estado del lote: Recibido=1, Aceptado=2, Rechazado=3.
- Rol: ADM=1, REC=2, ING=3, GES=4, CLI=5.

## 5. Roles y permisos

| Rol | Descripción |
|---|---|
| ADM | Administrador |
| REC | Encargado de recepción |
| ING | Analista de procesos |
| GES | Gestor ambiental y de calidad |
| CLI | Cliente o aliado |

| Recurso | ADM | REC | ING | GES | CLI |
|---|---|---|---|---|---|
| Usuarios | Gestionar | - | - | - | - |
| Proveedores | Gestionar | Gestionar | - | - | - |
| Tipos de material | Gestionar | Consultar | Gestionar | Gestionar | Consultar |
| Lotes | Registrar y clasificar | Registrar y clasificar | Consultar | Consultar | - |
| Productos | Gestionar | Consultar | Gestionar | Consultar | Consultar |

## 6. Reglas de negocio

1. No se repiten la identificación del proveedor, el correo del usuario, ni el nombre
   del tipo de material o del producto.
2. La pureza y la contaminación van de 0 a 100.
3. El peso de un lote y el peso unitario de un producto son mayores a 0.
4. Un lote solo se registra con un proveedor y un tipo de material activos.
5. El código del lote se genera con el formato LOT-AAAA-NNNN.
6. Todo lote nuevo queda como Recibido.
7. Un lote se acepta si su pureza es mayor o igual al mínimo y su contaminación es
   menor o igual al máximo de su tipo de material; en otro caso se rechaza con el motivo.
8. Un lote clasificado no se puede volver a clasificar.
9. La contraseña de un usuario tiene al menos 8 caracteres.
10. Un administrador no puede desactivar su propia cuenta.