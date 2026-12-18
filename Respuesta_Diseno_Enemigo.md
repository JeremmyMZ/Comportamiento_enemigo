# Respuesta de diseño: Enemigo inteligente en Unity

## 1. Comparación de las tres alternativas para abandonar la persecución

| Criterio | A. Distancia al personaje | B. Distancia al área de patrulla (segmento AB) | C. Distancia a la última posición de patrulla |
| :--- | :--- | :--- | :--- |
| **Condición** | El jugador se separa más de `X` unidades del enemigo. | El enemigo se aleja más de `X` unidades del punto más cercano del segmento `AB`. | El enemigo se aleja más de `X` unidades del punto donde dejó `PingPong()`. |
| **Ventajas** | Muy simple de implementar (una sola resta entre dos posiciones). Útil para enemigos cazadores en mapas abiertos. | Delimita un territorio real y simétrico alrededor de toda la ruta. Evita que el jugador atraiga al enemigo fuera de su zona (*kiting*). El retorno es corto y natural. | Implementación sencilla (guardar un `Vector3` al iniciar la persecución). Garantiza un radio máximo desde el punto de detección. |
| **Limitaciones / riesgos** | **Problema de *kiting*:** si el jugador corre manteniendo siempre una distancia menor a `X` (por ejemplo, justo dentro del rango), puede arrastrar al enemigo por todo el mapa indefinidamente sin superar nunca el umbral. | Requiere un cálculo geométrico adicional (proyección de un punto sobre un segmento con producto punto y `Clamp01`). | El área permitida es asimétrica: si detecta al jugador en `A`, le permite alejarse menos hacia el lado de `B` que si lo detectó en el centro, generando límites inconsistentes según el momento de la detección. |

### Respuesta a las preguntas específicas

- **Opción A:** Si el personaje mantiene una separación constante menor que `X`, la condición de abandono **nunca se cumple**. El enemigo puede ser arrastrado hasta el extremo del mapa o hasta otras zonas de combate, rompiendo el diseño de nivel.
- **Opción B:** El territorio se delimita como una **cápsula 2D (estadio)** de radio `X` alrededor del segmento `AB`. Para calcular el punto más cercano del segmento `AB` a la posición `P` del enemigo (en el plano XZ):
  1. `ab = B - A`
  2. `t = Mathf.Clamp01(Vector3.Dot(P - A, ab) / ab.sqrMagnitude)`
  3. `closestPoint = A + ab * t`
  4. Si `(P - closestPoint).sqrMagnitude > X * X`, el enemigo superó su territorio y debe regresar a `closestPoint` antes de reanudar `PingPong()`.
- **Opción C:** Esa posición se debe guardar **exactamente en la transición de `Patrol` a `Chase`** (antes de empezar a llamar a `Follower()`). Su ventaja es que garantiza que el enemigo nunca se aleje más de `X` metros del punto de alerta y conoce exactamente a dónde volver; su limitación es que el territorio real depende del azar del instante en que detectó al jugador y no refleja la ruta completa `AB`.

---

## 2. Elección implementada y justificación

En [`EnemyBehavior.cs`](Assets/Scripts/EnemyBehavior.cs) se implementó la **Opción B: Distancia al área de patrulla (segmento AB)**, con el parámetro configurable `maxPatrolDistance` (`X = 6`) en el Inspector.

**Por qué conviene para este proyecto:**
1. **Evita exploits (*kiting*):** aunque el jugador mantenga al enemigo justo delante sin alejarse nunca más de `X` de él, en cuanto el enemigo rebasa el límite de su territorio regresa a patrullar.
2. **Territorio consistente:** el área de guardia no cambia según si el jugador fue visto cerca de `A`, cerca de `B` o en la mitad del recorrido.
3. **Retorno limpio y sin oscilaciones:** al pasar a `EnemyState.Return`, se calcula el punto válido más cercano del segmento (`returnTarget`) y **se desactiva `Looking()` durante el retorno**. Así el enemigo vuelve físicamente a su ruta sin rebotar entre `Chase` y `Return`, y solo reanuda `PingPong()` al llegar (`sqrMagnitude < 0.001f`).

---

## 3. Apoyo para la sustentación (conceptos clave)

- **Vectores de dirección:** `target - transform.position` apunta desde la posición actual hacia el objetivo; su magnitud es la distancia real entre ambos.
- **Distancias al cuadrado (`sqrMagnitude`):** se evita calcular `Mathf.Sqrt()` en cada fotograma comparando `vector.sqrMagnitude` contra `umbral * umbral` (por ejemplo `minDistance * minDistance`, `detectionRange * detectionRange`, `maxPatrolDistance * maxPatrolDistance`, o `0.001f` para llegada).
- **Producto punto (`Vector3.Dot`) en `Looking()`:** con `transform.forward` y la dirección normalizada hacia el jugador, el resultado es el coseno del ángulo entre ambos (`1` al frente, `0` perpendicular, `-1` detrás). Para un campo de visión total de `90°`, el semiángulo es `45°` y el umbral es `Mathf.Cos(45f * Mathf.Deg2Rad) ≈ 0.7071`. También se maneja el caso de distancia cero (`sqrDistance < 0.0001f`) para evitar divisiones por cero.
- **Máquina de estados (`EnemyState`):** `Patrol` (ejecuta `PingPong()` y evalúa `Looking()`) → `Chase` (ejecuta `Follower()` y evalúa `ShouldAbandonChase()`) → `Return` (ejecuta `ReturnToPatrol()` ignorando `Looking()`) → `Patrol`. En cada frame de `Update()` solo se ejecuta **una** función de movimiento.

---

## 4. Controles y configuración en la escena

- **Escena principal:** `Assets/Scenes/EnemigosScene.unity`
- **Animación:** `Assets/Characters/Animcaciones/Walking.fbx` configurado como **Humanoid** con loop y *in-place* (sin root motion), compartido mediante retargeting con `Enemigo` y `Player` a través de `Assets/Animations/CharacterWalk.controller`.
- **Controles del jugador (`PlayerMovement.cs`):** teclas **WASD** o **flechas** (New Input System).
- **Parámetros ajustables en `Enemigo` (`EnemyBehavior.cs`):**
  - `posA`, `posB`, `targetCharacter`, `animator`
  - `speed` (`2.8`), `returnSpeed` (`3.2`), `rotationSpeed` (`8`), `minDistance` (`2`)
  - `detectionRange` (`8`), `visionAngle` (`90`)
  - `maxPatrolDistance` (`6`) — valor `X` de la condición de abandono
