namespace Conversaciones;

internal sealed record Renglon(string Dibujo, string Titulo, string Texto, string? Color = null);

/// <summary>Lo que dice la ventana de ayuda.</summary>
internal static class Ayuda
{
    public static readonly (string Titulo, Renglon[] Renglones)[] Secciones =
    [
        ("Empezar y guardar",
        [
            new("mas", "Chat nuevo", "El + de una carpeta abre Claude Code ahí, con la memoria y la configuración de ese proyecto. Aparece en el panel con tu primer mensaje.", Estilo.Verde),
            new("1", "Escribí /save en la conversación", "Claude le suma a su tarjeta un recap corto (qué están haciendo y qué falta) y notas."),
            new("2", "Ponele nombre con /rename", "El panel muestra ese nombre, y se actualiza solo si lo cambiás."),
            new("3", "Guardá de nuevo cuando quieras", "Otro `/save` en la misma conversación actualiza su tarjeta, nunca la duplica. El recap se reescribe."),
            new("4", "Al 95% se guarda sola", "Cuando una conversación llega al 95% del punto en que Claude Code la compacta, corre `/save` y sigue con lo que estaba.")
        ]),
        ("Las carpetas",
        [
            new("derecha", "Desplegar y plegar", "Click en la fila. Plegada, igual se ven las charlas que estén abiertas."),
            new("•", "Qué charlas muestra", "Todas las que empezaron ahí o en una subcarpeta, guardadas o no: primero las abiertas y después las más recientes. Tu home muestra solo las que empezaron justo ahí."),
            new("mas", "Agregar una", "Desde el + de arriba. Las charlas de una carpeta que no agregaste se ven solo en el historial.", Estilo.Verde),
            new("lapiz", "Cambiarle el nombre", "Solo en el panel: en disco no cambia nada."),
            new("cerrar", "Quitarla", "Saca la carpeta del panel. No borra nada."),
            new("asa", "Ordenar", "Arrastrá de los seis puntitos para cambiar el orden de las carpetas.")
        ]),
        ("Cada tarjeta",
        [
            new("•", "Click en la tarjeta", "Abre la conversación en una terminal. Si ya está abierta, trae esa terminal al frente (en GNOME Terminal)."),
            new("“", "Recap", "Lo escribe `/save`. Mientras no haya, se ve tu último pedido, en cursiva."),
            new("barra", "Barra de contexto", "Cuánto de la ventana de contexto lleva esa conversación, según lo que informa Claude Code. Ámbar al 60%, roja al 85%."),
            new("punto", "Punto azul", "La conversación está abierta en una terminal."),
            new("borde", "Borde iluminado", "Claude está trabajando en esa conversación."),
            new("•", "Proyecto y rama", "La rama es la que tenía la carpeta cuando guardaste."),
            new("guardar", "Las que no guardaste", "Van en una fila simple, con su último pedido si no tienen nombre. Este botón las convierte en tarjeta.", Estilo.Verde)
        ]),
        ("Botones de la tarjeta",
        [
            new("antena", "Remote Control", "Verde: la conversación está disponible en el celular. Click para abrirla con Remote Control.", Estilo.Verde),
            new("etiqueta", "Etiquetas", "Etiquetas de colores que creás vos. Tocá este botón o las etiquetas de la tarjeta para ponerlas, crearlas, editarlas o borrarlas.", "#A78BFA"),
            new("archivar", "Archivar", "La esconde del panel sin borrar nada. Se recupera desde el archivo."),
            new("cerrar", "Quitar", "Le saca el recap, las notas y las etiquetas. La conversación sigue en su carpeta, como fila simple."),
            new("tacho", "Borrar", "Borra la conversación del disco. No se puede deshacer ni retomar. Una que esté abierta no se borra.", Estilo.Rojo)
        ]),
        ("La barra de arriba",
        [
            new("barra", "Cuota de tu cuenta", "Diario es la ventana de 5 horas y semanal la de 7 días. El ↻ marca cuándo se renueva cada una."),
            new("persona", "Tu cuenta", "La de Claude Code y la de GitHub que están en uso. Click para entrar con otra. La de Claude es una sola para todas las conversaciones.", "#86EFAC"),
            new("candado-cerrado", "Candado", "Fija la posición y deja el panel en modo discreto, sin fondo.", "#E0A45A"),
            new("pin", "Siempre arriba", "Verde: el panel queda por encima de las demás ventanas.", Estilo.Verde),
            new("archivar", "Archivo", "Se abre al costado, sin tapar el panel. Desde ahí cada archivada se devuelve, se quita o se borra."),
            new("historial", "Historial", "Todas las conversaciones de Claude Code que hay en disco, estén en el panel o no. Punto verde: guardada acá. Click para abrirla, y el + la guarda.", "#7DD3FC"),
            new("tamano", "Buscar y ordenar", "En el historial, escribí para filtrar por nombre o carpeta, y ordená por fecha o por tamaño."),
            new("tilde", "Tildar varias", "En el historial, tildá las que quieras y borralas juntas con una sola confirmación. Solo cuenta lo que se ve.", Estilo.Verde)
        ]),
        ("La ventana",
        [
            new("•", "Mover y estirar", "Se mueve desde la barra del título. Los costados cambian el ancho; el borde de abajo, cuánta lista se ve."),
            new("•", "Arranca con la computadora", "Y vuelve al lugar y tamaño en que la dejaste."),
            new("•", "Tus datos", "Recaps, notas y etiquetas viven en `~/.local/share/conversaciones`, y tus carpetas en `~/.config/conversaciones`. Para hacer un backup, cerrá el panel y copiá las dos.")
        ]),
        ("Desde la terminal",
        [
            new("•", "Guardar sin IA", "En Claude Code, `! conversaciones guardar` guarda al instante, sin recap ni notas."),
            new("•", "Abrir en remoto", "`conversaciones remoto` y parte del título."),
            new("•", "Borrar", "`conversaciones borrar` las lista; con el id, borra esa. Pide confirmar."),
            new("•", "Cerrar el panel", "`conversaciones cerrar`")
        ])
    ];
}
