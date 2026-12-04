# La Navidad Robada

Prototipo jugable en Unity 6 (URP) para el proyecto final del curso de Videojuegos.
Temática: **"Una Navidad distinta a la ordinaria"**.

## Historia
Gruñón, una criatura verde y gruñona, vive desde hace 53 años en una cueva del Monte Escarcha y odia la Navidad.
Una noche baja a **Villa Copito** para entrar a las casas mientras todos duermen y llevarse los regalos, los calcetines, las galletas y hasta los árboles.
En la última casa lo espera **Lulú**, una niña que le hace una pregunta que lo cambia todo. El jugador elige el final:
devolver todo (final feliz) o llevarse el saco al monte (final frío).

Los personajes y diálogos son originales e inspirados en los cuentos clásicos de quien quiso robarse la Navidad.

## Cómo jugar
| Tecla | Acción |
|---|---|
| WASD / flechas | Moverse |
| Mouse | Cámara |
| Shift | Correr (hace mucho ruido) |
| Ctrl o C | Caminar en silencio |
| E (mantener) | Robar |
| Esc | Pausa |

- Roba los regalos y el árbol de las tres primeras casas antes de que amanezca (6:00 a.m., 8 minutos reales).
- Los vecinos **sonámbulos** ven dentro de su cono de luz; los que **duermen** solo oyen. Si la barra de **Sospecha** se llena, te descubren.
- Los juguetes del piso rechinan si no pasas agachado.
- Al vaciar las tres casas se abre la casa de Lulú.

## Mecánicas incluidas
- Movimiento en tercera persona con `CharacterController` y `Time.deltaTime`.
- Cámara orbital con límite vertical, sensibilidad ajustable y colisión con paredes.
- Sigilo: ruido según cómo te mueves, visión con cono y línea de vista, oído, trampas de ruido.
- Objetivos por casa, puerta final que se desbloquea, reloj de la noche.
- Diálogo con decisiones y dos finales.
- Menú principal (Jugar, Cómo jugar, Créditos, Salir), pausa (Continuar, Reiniciar, Sensibilidad, Menú), derrota con Reintentar y pantalla de victoria.
- Retroalimentación: partículas, sonidos, avisos en pantalla, indicadores `z z` / `?` / `!` sobre los vecinos.
- Música y efectos generados por código (sin assets externos).

## Abrir el proyecto
1. Unity **6000.3.27f1** (Unity 6.3 LTS) desde Unity Hub.
2. Abre la escena `Assets/_Game/Scenes/MainMenu.unity` y presiona Play.
3. Si las escenas no existen, usa el menú **Navidad Robada → Construir escenas** (las genera `Assets/_Game/Editor/GameBuilder.cs`).

## Estructura
```
Assets/_Game/
├─ Editor/GameBuilder.cs      → construye el menú y el pueblo con primitivas
├─ Scenes/                    → MainMenu y Villa
├─ Scripts/Core/              → GameManager, AudioFX, FX, GameText (todos los textos)
├─ Scripts/Player/            → PlayerController, ThirdPersonCamera, Interactor
├─ Scripts/World/             → House, Stealable, Villager, NoiseTrap, FinalEncounter
└─ Scripts/UI/                → UIManager, UIFactory, MainMenu
```
