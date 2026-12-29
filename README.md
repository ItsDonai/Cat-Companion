# CatCompany

Un gato de pixel art que pasea por el escritorio de Windows. Se echa a dormir,
persigue el láser y trepa por los bordes de las ventanas. Puedes dejarlo explorar
por su cuenta o pausar el paseo mientras trabajas.

**Versión 0.2 experimental** · C# y Windows Forms · Windows de 64 bits

Consulta la [hoja de ruta](ROADMAP.md) para conocer los próximos hitos,
las cuatro personalidades y la propuesta de estilo pixel art.

## Jugar con el gato

Si ya tienes `CatCompany-0.2.exe`, ábrelo con doble clic. El ejecutable lleva
los gráficos integrados. Para cerrarlo, haz clic derecho sobre el gato y elige **Salir**.

| Acción | Cómo hacerlo |
| --- | --- |
| Saltar | Haz clic izquierdo sobre el gato. |
| Moverlo | Arrástralo con el botón izquierdo y suéltalo. |
| Jugar con el láser | Haz clic derecho, selecciona **Láser** y mueve el cursor durante 15 segundos. |
| Darle comida o un ovillo | Elige el objeto en el menú y mueve el cursor. A los dos segundos caerá hacia el suelo. |
| Probar una trepada | Elige **Trepar por una ventana** o **Trepar por el escritorio**. |
| Dejarlo quieto | Activa **Pausar paseo**. También puedes desactivar solo la exploración automática. |

Para probar los saltos entre ventanas, abre dos ventanas sin maximizar y deja
espacio libre sobre sus bordes superiores. El gato usa el área de trabajo que
Windows comunica para cada monitor, incluida la reserva de la barra de tareas vertical.

La detección de bordes es experimental. Las ventanas superpuestas pueden limitar
los destinos disponibles. Los globos expresan reacciones breves al juego.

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
3. Cierra la versión 0.2 si está abierta y ejecuta lo siguiente desde la raíz del proyecto.

   ```powershell
   .\compilar.cmd
   .\CatCompany-0.2.exe
   ```

### Pruebas

Ejecuta las pruebas internas en una sesión gráfica de Windows.

```powershell
$p = Start-Process .\CatCompany-0.2.exe -ArgumentList '--test' -Wait -PassThru
$p.ExitCode
```

El código de salida esperado es `0`. Las pruebas comprueban el dibujo de los
estados del gato, saltos, escalada y juguetes. Comprueba también los saltos
manualmente con ventanas reales si modificas el movimiento.

## Contribuir

La ventana y las animaciones están en [CatCompany.cs](CatCompany.cs).
[Juegos.cs](Juegos.cs) gestiona los objetos y globos, y
[Movimiento.cs](Movimiento.cs) detecta superficies y calcula trayectorias.
Al proponer cambios, indica cómo los probaste y evita incluir binarios o sprites.

## Licencias

El código y la documentación se distribuyen bajo la [licencia MIT](LICENSE).
Los gráficos de Elthen tienen [condiciones independientes](CREDITS.md).
