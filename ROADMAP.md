# Hoja de ruta de CatCompany

Queremos que cada gato tenga costumbres reconocibles. Al soltar un ovillo,
uno podría darle un toque y seguir paseando, otro salir corriendo detrás
de él y un tercero observarlo desde la puerta de su casita.

**Estado actual:** v0.5 en desarrollo. Queda pendiente la prueba física multimonitor de la v0.3. Las versiones
siguientes indican el orden previsto de trabajo, sin fechas comprometidas.

## Principios

- El escritorio sigue siendo del usuario. El gato no mueve el cursor, no roba
  el foco y no bloquea la interacción con otras aplicaciones.
- La atención es voluntaria. Los gatos pueden entretenerse y descansar solos.
  No enferman ni mueren por ausencia del usuario.
- Las decisiones y el guardado funcionan localmente, sin cuenta ni telemetría.
- El usuario puede pausar u ocultar a sus gatos y recuperar los que pierda de vista.

## v0.1 y v0.2 · Prototipo disponible

- [x] Gato animado sobre fondo transparente, paseo autónomo, descanso y arrastre.
- [x] Menú contextual, pausa, tamaños y exploración automática opcional.
- [x] Láser, ovillo, comida y reacciones breves en globos de texto.
- [x] Primeras pruebas de salto, trepada y detección de ventanas.

La v0.2 es un prototipo de un solo gato. La detección de superficies y las
animaciones de escalada todavía necesitan ajustes.

## v0.3 · Movimiento y entorno

- [x] Separar movimiento, detección de ventanas, animación y decisiones.
  Mantener la posición y el estado de cada gato independientes desde esta etapa.
- [x] Caminar, trotar y correr con aceleración y frenado.
- [x] Agacharse, calcular el alcance, saltar y ajustar la recuperación al aterrizar.
- [x] Caer por gravedad al soltar al gato o perder la superficie de apoyo.
- [x] Asomarse al borde y evaluar el siguiente salto durante la exploración.
- [x] Planificar rutas entre ventanas y recurrir a la escalada si no hay ruta de saltos.
- [x] Distinguir los tramos visibles de ventanas superpuestas. Seguir la
  plataforma si se mueve y caer si desaparece, se minimiza o se cierra.
- [x] Trepar por laterales visibles, seguir ventanas móviles y respetar el área de trabajo.
- [x] Comprobar la barra vertical derecha en ultrawide y simular las cuatro posiciones,
  monitores con coordenadas negativas y escalas del 100 %, 125 %, 150 % y 200 %.
- [ ] Validar visualmente el cruce entre dos monitores físicos con escalas distintas.

**Prueba de cierre.** En un escritorio de 3440 × 1440 con barra vertical derecha,
el gato trepa sin cubrir los iconos, salta entre dos ventanas alcanzables y
aterriza dentro del área útil al cerrar la ventana que lo sostiene.

## v0.4 · Nombre, personalidad y hábitos

- [x] Permitir asignar y cambiar el nombre y la personalidad de cada gato.
  Conservar ambos datos al reiniciar la aplicación.
- [x] Empezar con cuatro perfiles sencillos. Cada uno cambia la frecuencia y
  la intensidad de las acciones. El hambre, el sueño y lo que sucede alrededor
  también influyen en la decisión.
- [x] Simular hambre y energía durante la sesión y recuperarlas al comer o dormir.
- [x] Simular afecto, diversión, aburrimiento, curiosidad,
  estrés y sensación de frío o calor. Mantener estas necesidades en segundo plano.

| Perfil | Rutina | Ejemplo de reacción |
| --- | --- | --- |
| Tranquilo | Pasa la mayor parte del tiempo caminando. Pide poca atención. | Se acerca al ovillo, le da un empujón suave y sigue paseando. |
| Rebelde | Explora por su cuenta y a veces ignora el cursor. | Puede dejar pasar el láser o intentar interrumpir el juego de otro gato. |
| Juguetón | Busca compañía y propone juegos con más frecuencia que el tranquilo. | Persigue el ovillo varias veces y luego invita a jugar de nuevo. |
| Tímido | Suele alejarse de movimientos bruscos, objetos nuevos y otros gatos. | Espera a estar solo junto al plato para comer. Si hay compañía constante, busca otro lugar tranquilo. |

**Prueba de cierre.** Al repetir el mismo juego con distintos perfiles se aprecian
diferencias en ritmo e iniciativa. Los comportamientos sociales se probarán
con varios gatos en la v0.5.

## v0.5 · Bandeja de Windows, convivencia y emociones

- [x] Mostrar un único icono de CatCompany en el área de notificación, junto
  al reloj. Al pulsarlo, abrir **Mis gatos**, incluso si todos están ocultos.
- [x] Mostrar retrato, nombre, personalidad y actividad de cada gato. Permitir
  añadir, localizar, editar, pausar y mostrar u ocultar a cada uno.
- [x] Incluir controles para pausar a todos, reanudar y salir. Adaptar el
  panel a barras verticales y horizontales sin salir de la pantalla.
- [ ] Permitir que varios gatos compartan el escritorio, se acerquen y jueguen.
  Si uno se retira, el otro deja de insistir. El rebelde puede provocar una
  persecución breve, pero debe respetar el descanso y la hora de comer.
- [ ] Sustituir las frases de los globos por pictogramas pixel art. Conservar
  nombres, menús y descripciones accesibles en texto dentro del panel.
- [ ] Reaccionar a caricias, despertares, arrastres repetidos y al regreso
  del usuario. Espaciar las reacciones para evitar avisos constantes.

**Prueba de cierre.** Desde la bandeja se puede localizar a un gato tímido,
ocultar al rebelde y comprobar que el tímido se acerca al plato cuando queda solo.
Ocultar a todos y volver a mostrarlos conserva sus identidades.

## v0.6 · Casita, juguetes y comida

- [ ] Colocar y mover una casita en el escritorio. Cada gato decide si duerme
  dentro, en una cama o sobre una ventana. La casita es opcional.
- [ ] Mostrar que la casita está ocupada con una cola asomada o un símbolo
  de sueño. Indicar en **Mis gatos** quién duerme dentro.
- [ ] Si se retira la casita, devolver a sus ocupantes a una superficie segura.
  Recordar la posición de los objetos entre sesiones.
- [ ] Refinar el acecho del láser, los rebotes del ovillo y el uso compartido
  del comedero. Añadir pelota, caja, ratón de juguete y mariposa.
- [ ] Incorporar bebedero, cama, rascador y manta según las necesidades del gato.

**Prueba de cierre.** Un gato puede dormir dentro mientras otro juega fuera.
Ambos siguen localizables si se mueve o retira la casita.

## v0.7 · Arte original y apariencias

### Dirección artística propuesta

El punto de partida es un **pixel art cálido y doméstico**, con siluetas
redondeadas, orejas bien definidas y una cola expresiva. Estas pautas son una
propuesta para prototipar. Todavía no hay diseños definitivos.

| Elemento | Primera prueba visual |
| --- | --- |
| Gatos | Cuadros de 32 × 32 píxeles, vista lateral y patas alineadas al mismo suelo. Probar primero una silueta en movimiento. |
| Color | Contorno ciruela oscuro, luces crema y acentos terracota y verde salvia. Dos o tres tonos por material. |
| Globos | Iconos de 16 × 16 píxeles sobre fondo marfil, borde oscuro y punta corta hacia el gato. Una emoción por globo. |
| Casita | Tejado bajo de terracota, entrada en arco y cojín visible. Mantener la entrada a escala del gato. |
| Bandeja | Probar una cabeza de gato con dos orejas y espacio entre ellas a 16 y 32 píxeles, sobre fondos claros y oscuros. |
| Animación | Escalado entero sin suavizado. Distinguir personalidades con la postura, el ritmo y la cola, independientemente del pelaje. |

### Vocabulario de los globos

| Estado | Pictograma que se dibujará | Gesto de apoyo |
| --- | --- | --- |
| Felicidad o afecto | Corazón | Ojos cerrados y cola levantada |
| Tristeza | Lágrima | Cabeza baja |
| Enojo | Marca de enfado de cuatro puntas | Orejas hacia atrás |
| Frío | Copo de nieve | Se hace un ovillo |
| Calor | Sol | Se estira |
| Hambre | Plato con un pez | Mira hacia el comedero |
| Sueño | Luna creciente | Bosteza |
| Curiosidad | Lupa | Inclina la cabeza |
| Susto | Destello puntiagudo | Da un salto corto |
| Aburrimiento | Ovillo inmóvil con hilo suelto | Mueve la punta de la cola |

- [ ] Probar primero un gato, una casita y cuatro iconos de emoción sobre
  fondos claros, oscuros y ventanas con mucho detalle.
- [ ] Crear una plantilla común para paseo, carrera, salto, trepada, juego,
  aseo, comida y sueño. Añadir movimientos de ojos, orejas y cola.
- [ ] Preparar variantes blanca, negra, naranja, gris, tricolor, siamesa y
  atigrada. Permitir cambiar de apariencia sin perder nombre ni personalidad.
- [ ] Documentar la autoría y licencia de los recursos originales antes de
  publicarlos. Mantener aparte los [recursos de Elthen](CREDITS.md).

**Prueba de cierre.** A tamaño pequeño se distinguen las emociones por la forma,
incluso en escala de grises. El proyecto se puede compilar con el arte propio
sin descargar la hoja de terceros.

## v0.8 · Memoria y personalización

- [ ] Guardar fecha de adopción, confianza, juguetes, comidas y lugares favoritos.
- [ ] Añadir accesorios, collares y un panel de preferencias por gato.
- [ ] Permitir exportar e importar perfiles locales y migrar los guardados
  de versiones anteriores sin perder gatos ni duplicarlos.

**Prueba de cierre.** Exportar un gato e importarlo en otra instalación conserva
su identidad y preferencias aunque cambie la distribución de monitores.

## v0.9 · Integración con Windows y rendimiento

- [ ] Inicio automático opcional, modo no molestar, atajos y control de sonido.
- [ ] Ocultar gatos durante presentaciones y ofrecer un modo de juego automático.
- [ ] Elegir monitores y zonas permitidas. Añadir modo de bajo consumo.
- [ ] Evaluar actualizaciones opcionales sin exigir conexión para jugar.

**Prueba de cierre.** Medir CPU y memoria con uno y varios gatos. Como objetivo
inicial para un gato en reposo, buscar menos del 1 % de CPU y 100 MB de RAM.
Registrar equipo y condiciones de la prueba. Son metas pendientes de medición.

### Modo de juego · Descanso automático

Al empezar una partida, los gatos descansan sin interrumpir al jugador. La
opción automática será configurable desde la bandeja, con un control manual
para activar o desactivar el descanso en cualquier momento.

**Detección propuesta**

- [ ] Identificar el ejecutable de la ventana activa y permitir marcarlo como
  juego o excepción. Dar prioridad a las preferencias del usuario, también
  en juegos en ventana o sin bordes.
- [ ] Evaluar si Steam y Xbox permiten identificar una partida activa. Tener
  el cliente abierto o descargar una actualización no debe activar el descanso.
- [ ] Probar el uso sostenido de GPU por la aplicación en primer plano como
  señal complementaria a la pantalla completa. Evitar que un pico de carga,
  un vídeo o un renderizado activen por sí solos el modo de juego.
- [ ] Procesar las señales localmente, sin guardar un historial de aplicaciones.

**Durante y después de la partida**

- [ ] Ocultar gatos, juguetes y globos, silenciar sonidos y suspender animaciones,
  movimiento y necesidades. Mantener la bandeja disponible sin tomar el foco.
- [ ] Ofrecer como alternativa dejar a los gatos dormidos en su casita en otro
  monitor, siempre fuera de la pantalla de juego.
- [ ] Mantener el descanso durante cambios breves de ventana con Alt+Tab.
  Al terminar, recuperar el estado de cada gato respetando los que ya estaban
  ocultos o en pausa y cualquier cambio manual durante la partida.

**Prueba de aceptación.** Con un gato activo, otro oculto y otro en pausa,
abrir Steam o Xbox, iniciar una partida, alternar de ventana y cerrar el juego.
Comprobar que el descanso empieza al jugar y que solo el gato activo vuelve
a pasear. Repetir con un juego independiente y con un editor de vídeo como
control para detectar falsos positivos.

## v1.0 · Lanzamiento estable

- [ ] Probar Windows 10 y 11, escalado, varios monitores y sesiones prolongadas.
- [ ] Revisar accesibilidad, traducciones al español e inglés y documentación.
- [ ] Automatizar compilaciones y pruebas. Publicar una versión portable en
  GitHub Releases y evaluar un instalador opcional.

**Prueba de cierre.** Una persona puede descargar la versión portable en un
equipo sin herramientas de desarrollo, crear su primer gato, abrir **Mis gatos**
y cerrar la aplicación sin descargar gráficos por separado.

## Ideas posteriores

### Linux · Posibilidad por evaluar después de la v1.0

Sin fecha ni versión comprometida. Primero probar una mascota transparente
con movimiento, arrastre y acceso a los controles en X11 y Wayland. Evaluar
.NET y Avalonia para la interfaz, manteniendo el comportamiento en Core.

Comprobar por separado la integración con GNOME y KDE Plasma, la detección de
ventanas, la bandeja y los monitores con distintas escalas. Si un escritorio
no permite detectar plataformas, evaluar un modo de paseo sin escalada.
Considerar también Steam Deck en modo escritorio. Decidir el alcance según
los resultados antes de anunciar compatibilidad.

### Otras ideas

Ciclos de día y noche, eventos estacionales, otras especies, modificaciones de
la comunidad, fotografías, sesiones de concentración y sonidos ambientales.
Se priorizarán después de validar la experiencia básica.
