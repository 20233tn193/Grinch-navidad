// Todos los textos del juego en un solo lugar, para poder cambiarlos sin tocar la lógica.
public static class GameText
{
    public const string GameTitle = "La Navidad Robada";
    public const string Subtitle = "Una noche en Villa Copito";

    public const string Hero = "Gruñón";
    public const string Girl = "Lulú";
    public const string Town = "Villa Copito";

    // ----- Introducción -----
    public static readonly string[] Intro =
    {
        "Hace 53 años que Gruñón vive en la cueva del Monte Escarcha... y hace 53 años que odia la Navidad.",
        "Cada diciembre, Villa Copito canta, cuelga luces y hace ruido. MUCHO ruido.",
        "Esta noche, mientras todos duermen, Gruñón bajará al pueblo a llevarse los regalos, los calcetines y hasta los árboles. Sin regalos no hay Navidad... ¿o sí?"
    };

    public const string IntroButton = "Siguiente";
    public const string IntroStart = "¡A robar la Navidad!";

    // ----- Ayudas -----
    public const string HintMove = "Roba los regalos y el árbol de cada casa antes del amanecer.";
    public const string HintSneak = "Los vecinos oyen tus pasos: mantén Ctrl para caminar sin ruido.";
    public const string HintTrap = "¡Crack! Pisaste un juguete. Pasa agachado (Ctrl) sobre ellos.";
    public const string FinalUnlocked = "Las casas están vacías... la puerta de la última casa se abrió.";
    public const string FinalLocked = "Cerrada con candado. Primero saquea las otras casas.";

    public static string HouseDone(string house) => $"¡{house}: casa saqueada!";
    public static string Steal(string item, int points) => $"Mantén [E] para robar: {item}  (+{points})";

    // ----- Derrota / victoria -----
    public const string CaughtTitle = "¡Te descubrieron!";
    public const string CaughtReason = "Un vecino despertó y encendió la luz. Gruñón huyó al monte con las manos vacías.";
    public const string DawnTitle = "Amaneció";
    public const string DawnReason = "Salió el sol y el pueblo despertó. Gruñón no terminó a tiempo.";

    public const string HappyTitle = "Final feliz";
    public const string HappyBody =
        "Gruñón bajó el saco y devolvió cada regalo, cada calcetín y cada árbol antes de que el pueblo despertara.\n\n" +
        "Esa noche aprendió que la Navidad no se guarda en cajas: se comparte. Al día siguiente, por primera vez en 53 años, cenó acompañado.";

    public const string ColdTitle = "Final frío";
    public const string ColdBody =
        "Gruñón cargó el saco hasta la cueva del Monte Escarcha. Tenía todos los regalos del pueblo...\n\n" +
        "...pero a la mañana siguiente escuchó a Villa Copito cantar igual que siempre. La cueva nunca se había sentido tan vacía.";

    // ----- Encuentro final con Lulú -----
    public const string LuluLine1 = "¿Hola? ¿Quién eres? ¿Eres un Santa Clos... verde? ¿Por qué te llevas nuestros regalos?";
    public const string AnswerLie = "Eh... los llevo a envolver otra vez. Quedaron chuecos.";
    public const string AnswerTruth = "Porque odio la Navidad. Tanto ruido, tanta luz, tanta alegría.";
    public const string LuluAfterLie = "Mmm... mi abuela dice que quien dice mentiras en Navidad se queda sin ponche. Pero está bien.";
    public const string LuluAfterTruth = "¿La odias? Yo antes creía que la Navidad eran los regalos. Abría todo y luego me aburría.";
    public const string LuluLine2 = "Pero el año pasado se nos quemó la cena y nadie se enojó. Nos reímos juntos toda la noche. Creo que la Navidad es eso: no estar solo.";
    public const string GrunonLine1 = "...Yo siempre estoy solo. Allá arriba, en el monte.";
    public const string LuluLine3 = "Entonces ven a cenar con nosotros mañana. Te guardo un lugar junto al árbol.";
    public const string GrunonLine2 = "(Algo raro pasa en el pecho de Gruñón... se siente tibio.)";
    public const string ChoiceReturn = "Devolver todo a Villa Copito";
    public const string ChoiceKeep = "Llevarse el saco al monte";
    public const string Continue = "Continuar";

    // ----- Menús -----
    public const string Play = "Jugar";
    public const string HowTo = "Cómo jugar";
    public const string Credits = "Créditos";
    public const string Quit = "Salir";
    public const string Back = "Volver";
    public const string Resume = "Continuar";
    public const string Restart = "Reiniciar";
    public const string Retry = "Reintentar";
    public const string PlayAgain = "Jugar de nuevo";
    public const string MainMenu = "Menú principal";
    public const string Paused = "Pausa";

    public const string HowToText =
        "OBJETIVO\nEntra a las casas de Villa Copito y roba los regalos y el árbol de cada una antes de que amanezca (6:00 a.m.). " +
        "Cuando vacíes las tres primeras casas se abrirá la última... y ahí alguien te está esperando.\n\n" +
        "CONTROLES\nWASD / flechas: moverse\nMouse: mover la cámara\nShift: correr (hace mucho ruido)\nCtrl o C: caminar en silencio\n" +
        "E (mantener): robar\nEsc: pausa\n\n" +
        "SIGILO\nLos vecinos sonámbulos ven lo que está dentro de su cono de luz. Los que duermen solo te oyen. " +
        "La barra de SOSPECHA sube si te ven o te oyen; si se llena, te descubren. Los juguetes del piso rechinan si no vas agachado.";

    public const string CreditsText =
        "LA NAVIDAD ROBADA\nPrototipo para el curso de Videojuegos\n\n" +
        "Programación, diseño y niveles: 20233tn193\n\n" +
        "Hecho en Unity 6 (URP)\nPersonajes y escenarios hechos con primitivas\nMúsica y efectos de sonido generados por código\n\n" +
        "Temática: \"Una Navidad distinta a la ordinaria\"\nInspirado en los cuentos clásicos de quien quiso robarse la Navidad.";
}
