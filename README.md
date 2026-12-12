# Practica10

Práctica 10 de Interfaces Inteligentes

- **Autor:** Sonia Frías Jiménez
- **ALU** alu0101492513@ull.edu.es
- **Versión de Unity:** 6.6

El objetivo de la práctica es construir una aplicación para Android en Unity utilizando la plantilla Universal Render Pipeline (URP) que lea los sensores del dispositivo móvil (brújula, acelerómetro y GPS) junto con la entrada táctil para controlar el movimiento, la orientación y las animaciones de un personaje en pantalla horizontal.

# Ejercicio 1

El ejercicio consiste en crear una aplicación que muestre en la UI los valores de todos los sensores disponibles del dispositivo móvil, para ello se ha creado el script [`SensorReader.cs`](ejercicio1/SensorUIReader.cs), que habilita todos los dispositivos de tipo `Sensor` detectados en `InputSystem.devices` y actualiza cada 0.2 segundos un componente `TextMeshProUGUI` con sus controles y valores (`Vector3Control`, `QuaternionControl`, `AxisControl` e `IntegerControl`).

### Prueba
Valores tomados en la clase
![resultados](Ejercicio1/ResultadosClase.jpeg)
Valores tomados en los jardines de la ESIT
![resultados](Ejercicio1/ResultadosEsit.jpeg)

En ambas capturas se detectan 17 dispositivos totales y los mismos 10 sensores activos, aunque ni el contador de pasos (AndroidStepCounter) ni el sensor de proximidad (AndroidProximity) respondieron durante las pruebas. Además, se aprecia claramente que la toma de la ESIT se realizó en el exterior gracias al salto en el sensor de luz (AndroidLightSensor), que pasa de 152,00 en clase a 9952,00 en el exterior.

# Ejercicio 2

> [!IMPORTANT] 
> Para que funcione correctamente es necesario configurar `Active Input Handling` en **Both**, de modo que convivan el nuevo Input System y las APIs clásicas de Unity.

## Configuración previa del árbol Animator

Antes de programar el control por sensores se ha configurado el controlador `PersonajeAnimator` asignado a `Player-URP` utilizando las animaciones proporcionadas por el asset.

Para gestionar el movimiento se ha creado el parámetro entero `MoveState`:

- 0: Idle
- 1: RunForward
- 2: RunBackward
- 3: RunLeft
- 4: RunRight
- 5: RunForwardLeft
- 6: RunForwardRight

Se conecta Idle con los seis estados de carrera sin *Has Exit Time* para que el cambio de dirección al inclinar el móvil sea inmediato. Además, se han añadido los parámetros `Trigger` `Attack` y `Jump` para las acciones de un solo disparo y el booleano `IsDead` para pasar a `Death` cuando se agota el tiempo fuera del rango GPS y reiniciar en `Idle` al volver.

### Árbol Animator
![imagen](Ejercicio2/animator.png)

### Funcionamiento

El comportamiento del personaje se gestiona en el script [`CharacterSensorsController.cs`](Ejercicio2/CharacterSensorsController.cs) junto con `CharacterController` y el controlador `PersonajeAnimator`. Para depurar, se ha añadido un método OnGUI() que muestra información sobre los sensores.

1. Orientación con la brújula

Se activa Input.compass.enabled y en cada fotograma se lee Input.compass.trueHeading aplicando un desplazamiento de -90f grados para compensar la orientación LandscapeLeft. La rotación hacia el norte se suaviza mediante Quaternion.Slerp.

2. Movimiento y estados de animación con el acelerómetro

Se lee la aceleración del dispositivo desde Accelerometer.current (invirtiendo el eje `-accel.z` para avanzar según la orientación del móvil) y aplicando una zona muerta para evitar desplazamientos residuales en reposo. El vector resultante se proyecta sobre los ejes locales transform.right y transform.forward y se aplica con CharacterController.Move().

En función de la dirección de inclinación se actualiza el parámetro entero MoveState en PersonajeAnimator.

3. Acciones de un solo disparo (`Attack` y `Jump`)

**Attack:** se dispara el parámetro Trigger Attack cuando se detecta una pulsación en pantalla mediante Touchscreen.current.primaryTouch.press.wasPressedThisFrame.

**Jump:** se dispara el parámetro Trigger Jump cuando el valor absoluto de la aceleración vertical supera el umbral 1.6f.

4. GPS

Se inicia el servicio de localización con y una vez que el status pasa a "Running", se comprueba si la latitud y longitud de están dentro del rango configurado..

Si el dispositivo sale del rango válido comienza una cuenta atrás manteniendo el control del personaje para poder regresar a tiempo. Si permanece fuera más de 5 segundos IsDead pasa a ser verdadero. Al volver al rango, IsDead vuelve a ser falso y el personaje se recupera.

### Prueba

![gif](Ejercicio2/Gif_prueba.gif)

El siguiente gif muestra como al alejarse de la ESIT (rango válido) el personaje pasa al estado IsDead.
![gif](Ejercicio2/Gif_prueba2.gif)
