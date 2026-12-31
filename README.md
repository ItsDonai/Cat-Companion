# CatCompany

Un gato de pixel art que pasea por el escritorio de Windows. Se echa a dormir,
persigue el láser y trepa por los bordes de las ventanas. Puedes dejarlo explorar
por su cuenta o pausar el paseo mientras trabajas.

**Versión 0.5 en desarrollo** · C# y Windows Forms · Windows de 64 bits

Consulta la [hoja de ruta](ROADMAP.md) para conocer los próximos hitos,
las cuatro personalidades y la propuesta de estilo pixel art.

## Mis gatos

Abre **Mis gatos** con un clic en el icono de gato junto al reloj de Windows.
Si el icono está oculto, busca en el menú de iconos ocultos de la bandeja.
También puedes abrir el panel con clic derecho sobre cualquier gato.

- **Agregar gato** crea un perfil con nombre y personalidad.
- Selecciona una fila para editar, pausar, reanudar, mostrar u ocultar a ese gato.
- **Localizar** lleva al gato al suelo del monitor del panel, incluso si estaba oculto.
- **Quitar** elimina el perfil después de pedir confirmación.
- Con clic derecho en la bandeja puedes pausar, reanudar, ocultar o mostrar a todos.

Cerrar el panel mantiene la aplicación en la bandeja. **Salir de CatCompany**
cierra toda la sesión. Al reiniciar se muestran los gatos guardados. Si la
lista está vacía, se abre el panel para agregar uno.

## Encuentros entre gatos

Agrega dos gatos y déjalos cerca, sobre el suelo del mismo monitor o sobre
el mismo tramo visible de una ventana. En **Mis gatos** verás su actividad.

- Dos tranquilos se acercan y se saludan. El encuentro mejora su afecto.
- Un juguetón invita a jugar. Un rebelde puede iniciar una persecución breve
  si hay espacio. El juego reduce el aburrimiento.
- Si uno es tímido, toma distancia y el otro deja de insistir. Al comer
  también espera un poco si hay otro gato junto al plato.

Cada gato participa en un solo encuentro a la vez. Hay un descanso entre
encuentros y no se interrumpe a un gato dormido, ocupado con un juguete,
comiendo, estresado o en pausa. Puedes interrumpir el encuentro arrastrando,
ocultando o pausando a uno de los dos.

## Personalizar a tu gato

Haz clic derecho sobre el gato, abre **Perfil de Michi**, escribe un nombre
de hasta 24 caracteres, elige la personalidad y pulsa **Guardar**. La opción de perfil refleja el nombre y el perfil actuales.

| Personalidad | Cómo reconocerla |
| --- | --- |
| Tranquilo | Camina despacio y da un solo toque suave al ovillo. |
| Rebelde | Explora con frecuencia y a veces ignora el láser. |
| Juguetón | Persigue el ovillo varias veces y propone juegos. |
| Tímido | Se aleja de movimientos bruscos y espera hasta ocho segundos si el cursor sigue cerca del plato. |

Los nombres y personalidades se guardan en `%LOCALAPPDATA%\CatCompany\profile.txt.cats`.
La primera vez se lee el perfil de la v0.4 sin modificar el archivo original.
Las necesidades se reinician al abrir la aplicación. Pausar el paseo detiene
su evolución y cerrar la aplicación no genera necesidades pendientes.

## Cuidados

Haz clic derecho y abre **¿Cómo está?** para ver el estado del gato.

- **Afecto.** Pasa el cursor suavemente de un lado al otro sobre el gato o
  selecciona **Acariciar**. Si echa de menos el contacto, puede acercarse.
- **Diversión y aburrimiento.** Son extremos de una misma escala. El láser,
  el ovillo y la exploración le ayudan a entretenerse.
- **Curiosidad.** Motiva nuevas exploraciones. Si las desactivas, el gato
  puede pasear por la superficie en la que está.
- **Estrés.** Arrastrarlo repetidamente o despertarlo puede inquietarlo. Las
  caricias, el juego y el descanso lo tranquilizan.
- **Temperatura.** En **Ambiente virtual** elige frío, templado o cálido.
  La sensación cambia poco a poco y el descanso ayuda a recuperar el confort.
  El valor inicial es templado. La aplicación no utiliza sensores.
- **Hambre y energía.** La comida sacia al gato y las siestas le devuelven energía.

## Jugar con el gato

Si ya tienes `CatCompany-0.5-dev.exe`, ábrelo con doble clic. El ejecutable lleva
los gráficos integrados. Para cerrarlo, haz clic derecho sobre el gato y elige **Salir de CatCompany**.

| Acción | Cómo hacerlo |
| --- | --- |
| Saltar | Haz clic izquierdo sobre el gato. |
| Moverlo | Arrástralo con el botón izquierdo y suéltalo. |
| Jugar con el láser | Haz clic derecho, selecciona **Láser** y mueve el cursor durante 15 segundos. |
| Darle comida o un ovillo | Elige el objeto en el menú y mueve el cursor. A los dos segundos caerá hacia el suelo. |
| Planificar una ruta | Elige **Subir a la ventana más alta** para buscar saltos intermedios y recurrir a la escalada si hace falta. |
| Probar una trepada | Elige **Trepar por una ventana** o **Trepar por el escritorio**. |
| Dejarlo quieto | Activa **Pausar paseo**. También puedes desactivar solo la exploración automática. |

Para probar una ruta a tamaño 5×, coloca tres ventanas sin maximizar en
escalera, con los bordes superiores a unos 240, 480 y 720 píxeles del suelo.
Deja unos 100 píxeles de separación horizontal y evita tapar los bordes.
El gato camina hasta el punto de salida, se asoma durante medio segundo
y comprueba el siguiente salto. Si desaparece el destino, interrumpe la ruta.

**Saltar a otra ventana** busca rutas de salto sin recurrir a la escalada.

El gato usa el área de trabajo que
Windows comunica para cada monitor, incluida la reserva de la barra de tareas vertical.

El gato acelera y frena al desplazarse. Antes de saltar comprueba si puede
alcanzar la ventana según su tamaño y el tiempo de vuelo. Si queda demasiado
alta, prueba **Trepar por una ventana**. Al soltarlo desde arriba, cae sobre
la primera superficie visible donde quepa completo o sobre el suelo.

Para probar el seguimiento, suelta al gato sobre el borde superior de una
ventana y muévela. Mantiene su posición relativa incluso dormido o con el
paseo en pausa. Si otra ventana cubre parte del borde, solo camina por el
tramo visible. Si deja de caber donde está, cae a la siguiente superficie.

La detección usa los rectángulos de Windows. Los huecos transparentes y las
formas irregulares pueden contar como zonas cubiertas.
### Escalada y pantallas

**Trepar por una ventana** busca una esquina visible con un lateral libre.
El gato salta para agarrarse al borde inferior si está a su alcance. Si una
ventana queda demasiado alta, acércala al suelo. Durante el ascenso sigue
el lateral en movimiento y se suelta si otra ventana le corta el paso.

**Trepar por el escritorio** da prioridad a la barra vertical izquierda o
derecha. Con una barra horizontal elige el lateral más cercano. El límite es
el área de trabajo que informa Windows. Una barra con ocultación automática
puede no reservar espacio.

Arrastra al gato a otro monitor para cambiar de pantalla. También puede
cruzar con la ventana que lo sostiene. Los tamaños 3×, 5× y 8× se ajustan
al DPI de cada monitor y se redondean a píxeles enteros para mantener el
pixel art nítido. Las rutas autónomas se calculan dentro del monitor actual.

## Compilar desde el código fuente

Necesitas Windows de 64 bits con el compilador de .NET Framework 4.x.
El script usa `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.

1. Descarga el código o clona el repositorio desde PowerShell.

   ```powershell
   git clone https://github.com/ItsDonai/Cat-Companion.git
   cd Cat-Companion
   ```

2. Crea la carpeta `sprites` junto a `compilar.cmd`. Descarga
   [la hoja de Elthen](https://elthen.itch.io/2d-pixel-art-cat-sprites)
   y guárdala como `sprites\Cat Sprite Sheet.png`. Git ignora esta carpeta.
3. Cierra la versión de desarrollo si está abierta y ejecuta lo siguiente desde la raíz del proyecto.

   ```powershell
   .\compilar.cmd
   .\bin\CatCompany-0.5-dev.exe
   ```

### Pruebas

Ejecuta las pruebas internas en una sesión gráfica de Windows.

```powershell
$p = Start-Process .\bin\CatCompany-0.5-dev.exe -ArgumentList '--test' -Wait -PassThru
$p.ExitCode
```

El código de salida esperado es `0`. Las pruebas comprueban el dibujo de los
estados del gato, saltos, escalada y juguetes. Comprueba también los saltos
manualmente con ventanas reales si modificas el movimiento.

## Contribuir

### Arquitectura

[CatCompany.cs](CatCompany.cs) inicia la aplicación o las pruebas.

| Módulo | Responsabilidad |
| --- | --- |
| [CatSession](Windows/CatSession.cs) | Gestiona la bandeja, los perfiles, las ventanas y el reloj compartido. [CatPanel](Windows/CatPanel.cs) administra la lista. |
| [CatModel](Core/CatModel.cs) | Estado, decisiones y tiempo de simulación de una mascota. Recibe el entorno mediante `IDesktop`. |
| [SocialGroup](Core/SocialGroup.cs) | Coordina parejas, saludos, invitaciones, retiradas y persecuciones. |
| [Navigation](Core/Navigation.cs) | Busca la ruta con menos saltos por los tramos visibles y vuelve a evaluarla en cada parada. |
| [Movement](Core/Movement.cs), [Flight](Core/Flight.cs) y [ToyGame](Core/ToyGame.cs) | Movimiento y juego privados de cada gato. |
| [Desktop](Windows/Desktop.cs) | Consulta monitores, cursor y ventanas en orden de superposición. [Surface](Core/Surface.cs) calcula los tramos visibles. |
| [CatWindow](Windows/CatWindow.cs), [SpriteRenderer](Windows/SpriteRenderer.cs) y [FloatLayer](Windows/FloatLayer.cs) | Entrada, menús, animaciones y capas de juguetes y globos. |
| [Checks](Tests/Checks.cs) | Simula un escritorio y dos gatos independientes. Comprueba también el dibujo de los sprites. |

El núcleo usa coordenadas de pantalla. La posición horizontal indica el borde
izquierdo y la vertical corresponde al suelo bajo las patas. Mantén las llamadas
a Windows Forms y a las API nativas fuera de `Core/`.
Al proponer cambios, indica cómo los probaste y evita incluir binarios o sprites.

## Licencias

El código y la documentación se distribuyen bajo la [licencia MIT](LICENSE).
Los gráficos de Elthen tienen [condiciones independientes](CREDITS.md).
