namespace Conversaciones;

internal sealed record Renglon(string Dibujo, string Titulo, string Texto, string? Color = null);

/// <summary>Lo que dice la ventana de ayuda.</summary>
internal static class Ayuda
{
    public static readonly (string Titulo, Renglon[] Renglones)[] Secciones =
    [
        ("Empezar y guardar",
        [
            new("mas", "Chat nuevo", "Elegís una carpeta y se abre Claude Code ahí. Aparece en el panel con tu primer mensaje. Abajo de la lista podés agregar otras carpetas.", Estilo.Verde),
            new("1", "Escribí /save en la conversación", "Claude la guarda en este panel con un recap corto (qué están haciendo y qué falta) y notas."),
            new("2", "Ponele nombre con /rename", "El panel muestra ese nombre, y se actualiza solo si lo cambiás."),
            new("3", "Guardá de nuevo cuando quieras", "Otro `/save` en la misma conversación actualiza su tarjeta, nunca la duplica. El recap se reescribe."),
            new("4", "Al 95% se guarda sola", "Cuando una conversación llega al 95% del punto en que Claude Code la compacta, corre `/save` y sigue con lo que estaba.")
        ]),
        ("Cada tarjeta",
        [
            new("•", "Click en la tarjeta", "Abre la conversación en una terminal. Si ya está abierta, trae esa terminal al frente (en GNOME Terminal)."),
            new("“", "Recap", "Lo escribe `/save`. Mientras no haya, se ve tu último pedido, en cursiva."),
            new("barra", "Barra de contexto", "Cuánto de la ventana de contexto lleva esa conversación, según lo que informa Claude Code. Ámbar al 60%, roja al 85%."),
            new("punto", "Punto azul", "La conversación está abierta en una terminal."),
            new("borde", "Borde iluminado", "Claude está trabajando en esa conversación."),
            new("•", "Proyecto y rama", "La rama es la que tenía la carpeta cuando guardaste.")
        ]),
        ("Botones de la tarjeta",
        [
            new("antena", "Remote Control", "Verde: la conversación está disponible en el celular. Click para abrirla con Remote Control.", Estilo.Verde),
            new("etiqueta", "Etiquetas", "Etiquetas de colores que creás vos. Tocá este botón o las etiquetas de la tarjeta para ponerlas, crearlas, editarlas o borrarlas.", "#A78BFA"),
            new("archivar", "Archivar", "La esconde del panel sin borrar nada. Se recupera desde el archivo."),
            new("cerrar", "Quitar del panel", "Saca la tarjeta, pero la conversación sigue en disco: la podés volver a sumar desde el historial."),
            new("tacho", "Borrar", "Borra la conversación del disco. No se puede deshacer ni retomar. Una que esté abierta no se borra.", Estilo.Rojo),
            new("asa", "Ordenar", "Arrastrá de los seis puntitos para cambiar el orden. El orden se guarda.")
        ]),
        ("La barra de arriba",
        [
            new("barra", "Cuota de tu cuenta", "Diario es la ventana de 5 horas y semanal la de 7 días. El ↻ marca cuándo se renueva cada una."),
            new("persona", "Tu cuenta", "La de Claude Code y la de GitHub que están en uso. Click para entrar con otra. La de Claude es una sola para todas las conversaciones.", "#86EFAC"),
            new("candado-cerrado", "Candado", "Fija la posición y deja el panel en modo discreto, sin fondo.", "#E0A45A"),
            new("pin", "Siempre arriba", "Verde: el panel queda por encima de las demás ventanas.", Estilo.Verde),
            new("archivar", "Archivo", "Se abre al costado, sin tapar el panel. Desde ahí cada archivada se devuelve, se quita o se borra."),
            new("historial", "Historial", "Todas las conversaciones de Claude Code que hay en disco, estén en el panel o no. Punto verde: guardada acá. Click para abrirla, y el + la suma al panel.", "#7DD3FC"),
            new("tamano", "Buscar y ordenar", "En el historial, escribí para filtrar por nombre o carpeta, y ordená por fecha o por tamaño."),
            new("tilde", "Tildar varias", "En el historial, tildá las que quieras y borralas juntas con una sola confirmación. Solo cuenta lo que se ve.", Estilo.Verde)
        ]),
        ("La ventana",
        [
            new("•", "Mover y estirar", "Se mueve desde la barra del título. Los costados cambian el ancho; el borde de abajo, cuánta lista se ve."),
            new("•", "Arranca con la computadora", "Y vuelve al lugar y tamaño en que la dejaste."),
            new("•", "Tus datos", "Recaps, notas, etiquetas y orden viven en `~/.local/share/conversaciones`. Para hacer un backup, cerrá el panel y copiá esa carpeta.")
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
