# El Visor corre con permisos de administrador

## 1. Qué hace y por qué

El Visor se instala como una tarea programada que arranca con la sesión y corre con
privilegios altos (`RL HIGHEST`). O sea: el programa que queda en la máquina tiene permisos
de administrador de forma permanente, no solo cuando alguien lo abre a mano.

Eso no es un descuido ni una comodidad: es la condición para que el Visor pueda hacer su
trabajo sin que yo tenga que autorizar cada cosa.

Lo que necesita ese nivel:

- **Automatizar el escritorio.** Para abrir programas, escribir en ventanas de otras
  aplicaciones y manejar Office por COM, Windows exige que el proceso que lo hace esté al
  mismo nivel o por encima del que recibe la acción. Un Visor sin privilegios choca contra
  UIPI y las acciones se quedan en "aceptadas" sin llegar a nadie.
- **Instalar y actualizar programas.** Instalar Ollama, un modelo, un servidor de VNC o
  cualquier otro programa necesita administrador. Si el Visor lo puede hacer solo, no hay
  que interrumpirme con un aviso de UAC ni pedirme que ejecute nada.
- **Tocar servicios de Windows.** Registrar, arrancar o consultar un servicio (por ejemplo
  `tvnserver`) requiere permisos altos.
- **Escribir en carpetas protegidas** como `C:\Program Files` o la carpeta del propio Visor.
- **Cambiar configuración del equipo** que vive en el registro o en el firewall.

Si una versión futura del Visor dejara de arrancar elevada, eso es un **fallo**, no un
detalle: la mitad de lo anterior dejaría de funcionar en silencio.

## 2. Qué se puede automatizar así

Con ese permiso, el Visor puede hacer por su cuenta, sin que yo ejecute nada:

- Instalar y actualizar programas con sus instaladores silenciosos (`msiexec /qn`,
  `setup /S`, `choco`, etc.), comprobando antes y después qué quedó instalado.
- Instalar y configurar el servidor VNC local, con su contraseña, sin abrir puertos al
  exterior.
- Registrar tareas programadas y servicios.
- Leer y escribir archivos en cualquier carpeta del equipo.
- Automatizar Word, Excel, PowerPoint y el Explorador por COM y por UI Automation.
- Consultar el estado del hardware (tarjeta de video, memoria, discos, batería).
- Descargar modelos y programas de internet y verificarlos por tamaño o hash.

## 3. Qué no se puede automatizar así, y por qué

- **Avisos de seguridad de Windows (UAC) en escritorio seguro.** Un proceso elevado no
  puede pulsar esos avisos; eso lo tiene que decidir una persona. Por eso todo lo que el
  Visor necesite hacer, lo hace desde su propio proceso, sin pasar por un aviso.
- **Sesiones de otros usuarios.** El Visor vive en mi sesión. No puede entrar a la sesión
  de otra cuenta.
- **Cosas que dependen de la pantalla física cuando la sesión está desconectada.** Ahí
  Windows no tiene escritorio visible donde inyectar entrada; por eso el camino del VNC
  (que vive en la sesión de consola) es el que funciona en ese caso.
- **Decisiones que son mías.** Instalar algo que no pedí, mandar un correo en mi nombre,
  pagar o borrar archivos fuera de lo que la orden dice: el permiso técnico no convierte
  eso en algo que el Visor deba hacer solo.

## 4. El límite real de seguridad

Seré claro, sin prometer nada que no pueda sostener:

- **El Visor solo obedece al portal, y solo con el token de esta máquina.** Cada orden se
  acepta si viene del portal configurado y con el token que el Visor tiene guardado. Sin ese
  token, una petición no se ejecuta.
- **Todo queda en la bitácora.** Cada orden, cada paso, cada fallo y cada resultado se
  escribe en el registro del Visor, con hora. Eso incluye lo que el Visor decide no hacer y
  por qué. La bitácora es la que hace que un fallo se pueda encontrar en vez de adivinar.
- **El token es la llave.** Si alguien más tuviera el token de esta máquina, podría mandar
  órdenes como si fuera el portal: abrir programas, escribir, instalar. Con un proceso
  elevado detrás, eso es tanto como tener la máquina. Por eso el token no se comparte, no se
  publica y se puede cambiar; y por eso el Visor no acepta órdenes de ninguna otra dirección.
- **El Visor no se defiende de alguien que ya es administrador en la máquina.** Si alguien
  con permisos altos quiere hacer algo, no necesita al Visor: lo hace directamente. El
  permiso del Visor no agranda ese problema, pero tampoco lo resuelve.
- **La red es el otro límite.** El VNC local queda atado a `127.0.0.1` y sin regla de
  firewall: desde otra máquina de la red no se entra. Lo que sí viaja es lo que el Visor
  manda al portal (cuadros, estado), y eso va por la conexión del portal.

En resumen: el permiso de administrador es lo que permite que el Visor trabaje solo. Lo que
lo mantiene a raya no es el permiso, es que solo obedece a un portal concreto con un token
que yo controlo, y que todo lo que hace queda escrito.
