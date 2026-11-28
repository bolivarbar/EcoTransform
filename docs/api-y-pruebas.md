# EcoTransform SOA - API REST y avance de pruebas

## 1. Cómo ejecutar

| Componente | Comando | Dirección |
|---|---|---|
| API (desde la raíz) | `dotnet run --project src/EcoTransform.Api --launch-profile http` | http://localhost:5069 |
| Web (desde src/EcoTransform.Web) | `ng serve` | http://localhost:4200 |

Documentación interactiva: http://localhost:5069/swagger
Documento OpenAPI: http://localhost:5069/openapi/v1.json

Para usar Swagger UI: ejecutar el login, copiar el token y pegarlo en **Authorize**.

## 2. Servicios REST

| Método y ruta | Función | Roles |
|---|---|---|
| POST /api/auth/login | Iniciar sesión | Anónimo |
| GET /api/proveedores, GET /api/proveedores/{id} | Consultar | ADM, REC |
| POST, PUT, DELETE /api/proveedores | Crear, editar, desactivar | ADM, REC |
| GET /api/tipos-material?ruta= | Consultar | Autenticado |
| POST, PUT, DELETE /api/tipos-material | Crear, editar, desactivar | ADM, ING, GES |
| GET /api/lotes?estado=, GET /api/lotes/{id} | Consultar | ADM, REC, ING, GES |
| POST /api/lotes | Registrar | ADM, REC |
| POST /api/lotes/{id}/clasificar | Aceptar o rechazar | ADM, REC |
| GET /api/productos?ruta=, GET /api/productos/{id} | Consultar | Autenticado |
| POST, PUT, DELETE /api/productos | Crear, editar, desactivar | ADM, ING |
| GET, POST, DELETE /api/usuarios | Consultar, crear, desactivar | ADM |

PUT y DELETE se invocan sobre un registro concreto (`/{id}`).

## 3. Avance de pruebas

Pruebas manuales del primer bimestre (noviembre de 2026).

| N.º | Prueba | Resultado esperado | Estado |
|---|---|---|---|
| P01 | Login desde Swagger UI | 200 con token | Correcto |
| P02 | Consultar proveedores con token en Swagger | 200 con la lista | Correcto |
| P03 | Permisos de la API por rol | 200, 401 o 403 según el caso | Correcto |
| P04 | Proveedores: listar, crear, editar, desactivar | Cambios guardados | Correcto |
| P05 | Tipos de material: listar y filtrar por ruta | Lista filtrada | Correcto |
| P06 | Tipos de material: crear, editar, desactivar | Cambios guardados | Correcto |
| P07 | Tipos de material con pureza 150 | Rechazo (400) | Correcto |
| P08 | Productos: listar, crear, editar, desactivar | Cambios guardados | Correcto |
| P09 | Registrar lotes | Estado Recibido y código generado | Correcto |
| P10 | Clasificar un lote que cumple los criterios | Aceptado | Correcto |
| P11 | Clasificar un lote que no cumple | Rechazado con motivos | Correcto |
| P12 | Usuarios: listar, crear, desactivar | Cambios guardados | Correcto |
| P13 | Crear un usuario con correo repetido | Mensaje de conflicto | Correcto |
| P14 | Administrador desactiva su propia cuenta | Operación rechazada | Correcto |
| P15 | Token inválido en la aplicación web | 401 y regreso al login | Correcto |
| P16 | Menú, botones y rutas con REC | Según permisos | Correcto |
| P17 | Menú, botones y rutas con ING y GES | Según permisos | Correcto |

## 4. Pendiente de pruebas

- Pruebas de integración automatizadas.
- Verificación del rol CLI en la aplicación web.