# BubuPop

Juego de acción multijugador local en un tablero por casillas: coloca burbujas explosivas, rompe obstáculos, recoge power-ups y sé el último en pie.

Proyecto de la asignatura — Grupo 10.
---

## Cómo abrir el juego

### Jugar (build)
1. Descarga el .zip de la entrega y descomprímelo entero。
2. Abre BubuPop.exe (Windows).
3. Si vais a jugar con mando, conectadlo antes de abrir el juego.

### La IA
Los personajes que no controla ninguna persona los maneja la IA.

### Abrir el proyecto en Unity
1. Clona el repositorio: https://github.com/Syting730/BubuPop
2. Abre la carpeta con Unity 6000.6.2f1 desde Unity Hub
3. Abre la escena Assets/Scenes/Menu inicio y pulsa ▶ Play.

---

## Cómo se juega (tutorial)
1. En el menú principal elige:
   - Modo de juego: Clásico o Asalto al Diamante (Boss Volcán todavía no está disponible).
   - Nº de jugadores: de 1 a 4 jugadores reales. El resto de los 4 personajes los controla la IA.
   - Mandos: cada jugador pulsa A / ✕ en su mando, o Espacio / Enter en el teclado, para unirse (ver Controles).
   - Color: cada jugador real elige su color por turnos. Las IA se quedan con los que sobran.
2. Pulsa START.
3. Muévete por los pasillos y pon burbujas. Al cabo de 2 segundos explotan en cruz (2 casillas hacia cada lado):
   - Los muros grises no se rompen y paran la explosión.
   - Los obstáculos morados se rompen (y reaparecen al cabo de un tiempo).
   - Si la explosión te alcanza, pierdes una vida (tienes 3).
4. ¡Apártate de tus propias burbujas! Las casillas que van a explotar se marcan antes de la explosión.

### Modos de juego

Clásico
- Cada jugador tiene 3 vidas.
- Gana el último superviviente.

Asalto al Diamante
- La partida dura 3 minutos.
- El diamante aparece en el centro del tablero, rodeado de obstáculos.
- Cógelo pasando por al lado y llévalo a tu base.
- Mientras lo llevas vas más lento y no puedes poner burbujas.
- Si te quitan una vida, el diamante cae al suelo y cualquiera puede cogerlo.
- Puedes soltarlo cuando quieras con tu botón de soltar (Q, Ctrl derecho o B / ○ del mando).
- Puntos: diamante entregado 15, cristal 2, obstáculo roto 1, eliminar a un rival.
- Gana quien tenga más puntos al acabar el tiempo.

Boss Volcán

- La partida dura 5 minutos.
- En el centro del tablero hay un volcán gigante con 60 de vida. Cada burbuja que le alcanza le quita 3 (hacen falta 20 impactos).
- El volcán ataca con fuego en cruz. Antes del fuego, el suelo se marca en rojo para avisar.
- Tiene 3 fases: cuanta menos vida le queda, más ataca.
   - Fase 1 (60–30 de vida): fuego corto cada 5 segundos.
   - Fase 2 (menos de 30): fuego más largo cada 3 segundos.
   - Fase 3 (menos de 20): además, erupción: caen bolas de fuego encima de los jugadores (el suelo avisa antes).
- Si te alcanza el fuego reapareces, pero pierdes puntos.
- Puntos: impacto al volcán 3, golpe final 15, eliminar a un rival 5, obstáculo roto 1, te quema el fuego −3.
- La partida acaba cuando alguien derrota al volcán o se acaba el tiempo. Gana quien tenga más puntos.

### Power-ups
Aparecen en el tablero cada cierto tiempo. Se recogen pasando por encima.

- Escudo: invulnerable durante 5 segundos.
- Burbuja extra: permite tener una burbuja más a la vez (máximo 2 extra).
- Patín: vas un 50 % más rápido durante 5 segundos.


## Controles
Pueden jugar hasta 4 personas. Cada una elige **con qué juega**: la mitad izquierda del
teclado, la mitad derecha o un mando (Xbox o PlayStation, hasta 4 mandos a la vez).
Cada personaje solo obedece al teclado o mando de su jugador.

### Elegir el mando
Después de elegir el nº de jugadores sale la pantalla **«Pulsa A para unirte»**:
- Cada jugador pulsa **A / ✕** en su mando, o **Espacio** / **Enter** en el teclado.
  El primero que pulsa es el J1, el siguiente el J2…
- Para cambiar de mando, pulsa **B / ○** (o **Q** / **Ctrl derecho**) y vuelve a unirte con otro.
- Cuando estáis todos, pulsa **A / ✕** otra vez (o el botón Listo).


### Botones
| Acción | Teclado izquierda | Teclado derecha | Mando (Xbox / PlayStation) |
|---|---|---|---|
| Moverse | W A S D | Flechas | Stick izquierdo o cruceta |
| Poner burbuja | Espacio | Enter | A / ✕ |
| Soltar diamante | Q | Ctrl o Shift derecho | B / ○ |
| Pausa | Esc | Esc | Start / Options |

### Menús y pausa
Funcionan siempre con ratón, teclado y mando:
- Moverse por los botones: flechas, stick o cruceta. Aceptar: Enter o A / ✕.
- Volver atrás o salir de la pausa: **Esc** o **B / ○**.
