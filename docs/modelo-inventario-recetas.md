# EcoTransform SOA - Diseño del modelo de inventario y recetas

**Primer bimestre (semana 5). Solo diseño: todavía no está implementado.**

## 1. Objetivo

Definir cómo se controlará el material disponible (módulo 04) y cómo se describirá
la fabricación de cada producto (módulo 05), a partir de las entidades que ya existen:
Proveedor, TipoMaterial, Lote, Producto y Usuario.

## 2. Diagrama

```mermaid
erDiagram
    Lote ||--o{ MovimientoInventario : tiene
    Usuario ||--o{ MovimientoInventario : registra
    Producto ||--o{ Receta : tiene
    Receta ||--|{ VersionReceta : versiona
    VersionReceta ||--|{ InsumoReceta : usa
    VersionReceta ||--|{ EtapaReceta : define
    VersionReceta ||--o{ CriterioCalidad : exige
    EtapaReceta ||--o{ ParametroEtapa : configura
    TipoMaterial |o--o{ InsumoReceta : clasifica
```

## 3. Inventario

### MovimientoInventario

| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| LoteId | int | Lote afectado |
| Tipo | enum | Entrada=1, Salida=2, Reserva=3, LiberacionReserva=4, Perdida=5 |
| CantidadKg | decimal | Siempre mayor a 0 |
| Fecha | datetime | Fecha UTC |
| UsuarioId | int | Quién registró el movimiento |
| Motivo | string, opcional | Explicación |

El stock no se guarda en una columna; se calcula a partir de los movimientos:

- Existencia = Entradas - Salidas - Pérdidas
- Reservado = Reservas - Liberaciones
- Disponible = Existencia - Reservado

## 4. Recetas

### Receta
| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| ProductoId | int | Producto que fabrica |
| Nombre | string | Nombre de la receta |
| Activo | bool | Baja lógica |

### VersionReceta
| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| RecetaId | int | Receta a la que pertenece |
| NumeroVersion | int | 1, 2, 3... |
| Estado | enum | Borrador=1, Validada=2, Obsoleta=3 |
| CreadaPorId | int | Usuario que la creó |
| ValidadaPorId | int, opcional | Usuario que la validó |
| FechaCreacion | datetime | Fecha UTC |

### InsumoReceta
| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| VersionRecetaId | int | Versión de la receta |
| TipoMaterialId | int, opcional | Vacío en insumos no reciclados (por ejemplo, aglutinante) |
| Nombre | string | Nombre del insumo |
| ProporcionPct | decimal | Porcentaje de la mezcla |

### EtapaReceta
| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| VersionRecetaId | int | Versión de la receta |
| Orden | int | Posición en el proceso |
| Nombre | string | Por ejemplo: lavado, trituración |
| MermaPct | decimal | Pérdida estimada de masa |

### ParametroEtapa
| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| EtapaRecetaId | int | Etapa a la que pertenece |
| Nombre | string | Por ejemplo: temperatura, presión |
| Unidad | string | Unidad de medida |
| ValorMinimo | decimal | Límite inferior |
| ValorObjetivo | decimal | Valor recomendado |
| ValorMaximo | decimal | Límite superior (tolerancia) |
| Fuente | string, opcional | Referencia del valor |
| EsSupuesto | bool | Indica si es un supuesto educativo |

### CriterioCalidad
| Campo | Tipo | Descripción |
|---|---|---|
| Id | int | Clave primaria |
| VersionRecetaId | int | Versión de la receta |
| Indicador | string | Por ejemplo: espesor, humedad final |
| Unidad | string | Unidad de medida |
| ValorMinimo | decimal, opcional | Mínimo aceptable |
| ValorMaximo | decimal, opcional | Máximo aceptable |
| Fuente | string, opcional | Referencia del valor |
| EsSupuesto | bool | Indica si es un supuesto educativo |

## 5. Reglas de negocio

1. Solo los lotes aceptados ingresan al inventario, con una Entrada por su peso.
2. Ninguna salida, reserva o pérdida puede superar el stock que corresponda.
3. Los movimientos no se editan ni se borran; los errores se compensan con un movimiento nuevo.
4. La suma de las proporciones de los insumos de una versión debe ser 100 %.
5. El material reciclado de un insumo debe ser de la misma ruta que el producto.
6. En cada parámetro: mínimo <= objetivo <= máximo.
7. Una versión validada no se modifica; los cambios generan una versión nueva.
8. Cada receta tiene como máximo una versión validada vigente.
9. Todo parámetro o criterio debe citar su fuente o marcarse como supuesto.

## 6. Permisos previstos

| Módulo | ADM | REC | ING | GES | CLI |
|---|---|---|---|---|---|
| Inventario | Supervisar | Gestionar | Consultar | Consultar | Sin acceso |
| Productos y recetas | Habilitar | Sin acceso a recetas | Crear y editar | Validar | Fichas aprobadas |