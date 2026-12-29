using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tradução do jogo. O texto-fonte é o português; o idioma vem do celular:
/// português → PT, espanhol → ES, qualquer outro → EN.
///  - Loc.T("JOGAR") traduz um texto fixo.
///  - Loc.F("DIA {0} DE {1}", 3, 7) traduz um modelo e preenche os valores.
/// Textos que não estão na tabela ficam em português (nunca quebra).
/// Para testar: argumento -lang en / -lang es, ou PlayerPrefs "lang".
/// </summary>
public static class Loc
{
    public enum Lang { PT, EN, ES }

    static Lang? lang;

    public static Lang Current
    {
        get
        {
            if (lang.HasValue) return lang.Value;
            string forced = PlayerPrefs.GetString("lang", "");
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-lang");
            if (i >= 0 && i + 1 < args.Length) forced = args[i + 1];
            lang = forced switch
            {
                "pt" => Lang.PT,
                "en" => Lang.EN,
                "es" => Lang.ES,
                _ => Application.systemLanguage switch
                {
                    SystemLanguage.Portuguese => Lang.PT,
                    SystemLanguage.Spanish => Lang.ES,
                    _ => Lang.EN,
                },
            };
            return lang.Value;
        }
    }

    public static void Set(Lang value) => lang = value;

    public static string T(string pt)
    {
        if (string.IsNullOrEmpty(pt) || Current == Lang.PT) return pt;
        if (!Table.TryGetValue(pt, out var tr)) return pt;
        return Current == Lang.EN ? tr.en : tr.es;
    }

    public static string F(string ptTemplate, params object[] args) => string.Format(T(ptTemplate), args);

    // Português → (inglês, espanhol)
    static readonly Dictionary<string, (string en, string es)> Table = new Dictionary<string, (string, string)>
    {
        // ---------- Garagem ----------
        ["JOGAR"] = ("PLAY", "JUGAR"),
        ["MISSÕES"] = ("MISSIONS", "MISIONES"),
        ["MELHORIAS"] = ("UPGRADES", "MEJORAS"),
        ["LOJA"] = ("SHOP", "TIENDA"),
        ["BLOQUEADO"] = ("LOCKED", "BLOQUEADO"),
        ["PINTURA"] = ("PAINT", "PINTURA"),
        ["PISTA BLOQUEADA"] = ("TRACK LOCKED", "PISTA BLOQUEADA"),
        ["PISTA: {0}{1}"] = ("TRACK: {0}{1}", "PISTA: {0}{1}"),
        ["  (moedas x{0})"] = ("  (coins x{0})", "  (monedas x{0})"),
        ["{0}: FAÇA {1} m NA {2}"] = ("{0}: DRIVE {1} m ON {2}", "{0}: RECORRE {1} m EN {2}"),
        ["COMPRAR  {0}"] = ("BUY  {0}", "COMPRAR  {0}"),
        ["RECORDE: {0:N0} pts"] = ("BEST: {0:N0} pts", "RÉCORD: {0:N0} pts"),
        ["RECORDE: {0:N0}"] = ("BEST: {0:N0}", "RÉCORD: {0:N0}"),
        ["RECORDE: 0"] = ("BEST: 0", "RÉCORD: 0"),
        ["DÁ PARA COMPRAR: {0}!"] = ("YOU CAN BUY: {0}!", "¡YA PUEDES COMPRAR: {0}!"),
        ["PRÓXIMO CARRO: {0}  |  FALTAM {1}"] = ("NEXT CAR: {0}  |  {1} TO GO", "PRÓXIMO AUTO: {0}  |  FALTAN {1}"),
        ["PINTURA: {0}   |   NOVA COR: {1}"] = ("PAINT: {0}   |   NEW COLOR: {1}", "PINTURA: {0}   |   NUEVO COLOR: {1}"),
        ["FALTAM MOEDAS ({0})"] = ("NOT ENOUGH COINS ({0})", "FALTAN MONEDAS ({0})"),
        ["ORIG"] = ("ORIG", "ORIG"),
        ["ORIGINAL"] = ("ORIGINAL", "ORIGINAL"),
        ["VERMELHO"] = ("RED", "ROJO"),
        ["AZUL"] = ("BLUE", "AZUL"),
        ["VERDE"] = ("GREEN", "VERDE"),
        ["ROXO"] = ("PURPLE", "MORADO"),
        ["DOURADO"] = ("GOLD", "DORADO"),
        ["FECHAR"] = ("CLOSE", "CERRAR"),
        ["VER"] = ("VIEW", "VER"),
        ["PEGAR"] = ("CLAIM", "RECOGER"),
        ["OK"] = ("OK", "OK"),

        // ---------- Missões ----------
        ["MISSÕES DO DIA"] = ("DAILY MISSIONS", "MISIONES DEL DÍA"),
        ["NOVAS MISSÕES EM {0}"] = ("NEW MISSIONS IN {0}", "NUEVAS MISIONES EN {0}"),
        ["NOVAS MISSÕES EM 0:00:00"] = ("NEW MISSIONS IN 0:00:00", "NUEVAS MISIONES EN 0:00:00"),
        ["Missão"] = ("Mission", "Misión"),
        ["Junte {0} moedas"] = ("Collect {0} coins", "Junta {0} monedas"),
        ["Faça {0} raspões numa corrida"] = ("Make {0} near misses in one run", "Haz {0} roces en una carrera"),
        ["Percorra {0} m numa corrida"] = ("Drive {0} m in one run", "Recorre {0} m en una carrera"),
        ["Use o nitro {0}x"] = ("Use nitro {0}x", "Usa el nitro {0}x"),
        ["Jogue {0} partidas"] = ("Play {0} runs", "Juega {0} partidas"),
        ["Chegue ao combo x{0}"] = ("Reach combo x{0}", "Llega al combo x{0}"),
        ["PEGAR +{0}"] = ("CLAIM +{0}", "RECOGER +{0}"),
        ["FEITA"] = ("DONE", "HECHA"),
        ["BAÚ SEMANAL: {0}/{1} MISSÕES"] = ("WEEKLY CHEST: {0}/{1} MISSIONS", "COFRE SEMANAL: {0}/{1} MISIONES"),
        ["BAÚ SEMANAL: 0/12 MISSÕES"] = ("WEEKLY CHEST: 0/12 MISSIONS", "COFRE SEMANAL: 0/12 MISIONES"),
        ["BAÚ SEMANAL ABERTO! VOLTA NA SEGUNDA"] = ("WEEKLY CHEST OPENED! BACK ON MONDAY", "¡COFRE SEMANAL ABIERTO! VUELVE EL LUNES"),
        ["BAÚ SEMANAL: +{0} MOEDAS!"] = ("WEEKLY CHEST: +{0} COINS!", "COFRE SEMANAL: ¡+{0} MONEDAS!"),
        ["ABERTO"] = ("OPENED", "ABIERTO"),

        // ---------- Calendário / recompensas ----------
        ["RECOMPENSA DIÁRIA"] = ("DAILY REWARD", "RECOMPENSA DIARIA"),
        ["DIA {0} DE {1}"] = ("DAY {0} OF {1}", "DÍA {0} DE {1}"),
        ["DIA 1 DE 7"] = ("DAY 1 OF 7", "DÍA 1 DE 7"),
        ["DIA 7: {0}!"] = ("DAY 7: {0}!", "DÍA 7: ¡{0}!"),
        ["DIA {0}\n<size=120%>{1}</size>"] = ("DAY {0}\n<size=120%>{1}</size>", "DÍA {0}\n<size=120%>{1}</size>"),
        ["CARRO"] = ("CAR", "AUTO"),
        ["Volte todo dia! O dia 7 dá um carro exclusivo."] = ("Come back every day! Day 7 gives an exclusive car.", "¡Vuelve cada día! El día 7 da un auto exclusivo."),
        ["PEGAR 2X (VÍDEO)"] = ("CLAIM 2X (VIDEO)", "RECOGER 2X (VIDEO)"),
        ["+{0} MOEDAS"] = ("+{0} COINS", "+{0} MONEDAS"),
        ["{0} É SUA!"] = ("{0} IS YOURS!", "¡{0} ES TUYO!"),
        ["BAÚ\nGRÁTIS"] = ("FREE\nCHEST", "COFRE\nGRATIS"),
        ["BAÚ\n<size=70%>{0}</size>"] = ("CHEST\n<size=70%>{0}</size>", "COFRE\n<size=70%>{0}</size>"),
        ["BAÚ: +{0} MOEDAS!"] = ("CHEST: +{0} COINS!", "COFRE: ¡+{0} MONEDAS!"),
        ["2X\nMOEDAS"] = ("2X\nCOINS", "2X\nMONEDAS"),
        ["2X MOEDAS POR 10 MINUTOS!"] = ("2X COINS FOR 10 MINUTES!", "¡2X MONEDAS POR 10 MINUTOS!"),
        ["2X MOEDAS ATIVO!"] = ("2X COINS ACTIVE!", "¡2X MONEDAS ACTIVO!"),
        ["2X MOEDAS"] = ("2X COINS", "2X MONEDAS"),
        ["<size=70%>CALENDÁRIO: DIA 7\nVOCÊ ESTÁ NO DIA {0}</size>"] = ("<size=70%>CALENDAR: DAY 7\nYOU ARE ON DAY {0}</size>", "<size=70%>CALENDARIO: DÍA 7\nESTÁS EN EL DÍA {0}</size>"),

        // ---------- Natal ----------
        ["NATAL"] = ("CHRISTMAS", "NAVIDAD"),
        ["<size=70%>EVENTO DE NATAL\n{0}/{1} PRESENTES</size>"] = ("<size=70%>CHRISTMAS EVENT\n{0}/{1} GIFTS</size>", "<size=70%>EVENTO DE NAVIDAD\n{0}/{1} REGALOS</size>"),
        ["<size=70%>EXCLUSIVO DO NATAL</size>"] = ("<size=70%>CHRISTMAS EXCLUSIVE</size>", "<size=70%>EXCLUSIVO DE NAVIDAD</size>"),
        ["PICAPE DO NOEL CONQUISTADA!\n<size=75%>NATAL: {0}</size>"] = ("SANTA'S PICKUP WON!\n<size=75%>CHRISTMAS: {0}</size>", "¡CAMIONETA DE PAPÁ NOEL GANADA!\n<size=75%>NAVIDAD: {0}</size>"),
        ["PICAPE DO NOEL  {0}/{1} PRESENTES\n<size=75%>NATAL: {2}</size>"] = ("SANTA'S PICKUP  {0}/{1} GIFTS\n<size=75%>CHRISTMAS: {2}</size>", "CAMIONETA DE PAPÁ NOEL  {0}/{1} REGALOS\n<size=75%>NAVIDAD: {2}</size>"),
        ["ACABA EM {0} DIAS"] = ("ENDS IN {0} DAYS", "TERMINA EN {0} DÍAS"),
        ["ACABA EM {0} H"] = ("ENDS IN {0} H", "TERMINA EN {0} H"),
        ["ÚLTIMAS HORAS!"] = ("LAST HOURS!", "¡ÚLTIMAS HORAS!"),
        ["FELIZ NATAL!"] = ("MERRY CHRISTMAS!", "¡FELIZ NAVIDAD!"),
        ["pegue os presentes"] = ("grab the gifts", "atrapa los regalos"),
        ["PICAPE DO NOEL LIBERADA NA GARAGEM!"] = ("SANTA'S PICKUP UNLOCKED IN THE GARAGE!", "¡CAMIONETA DE PAPÁ NOEL DESBLOQUEADA!"),
        ["+{0} presentes"] = ("+{0} gifts", "+{0} regalos"),
        ["+{0} presentes   ({1}/{2} para a Picape do Noel)"] = ("+{0} gifts   ({1}/{2} for Santa's Pickup)", "+{0} regalos   ({1}/{2} para la Camioneta de Papá Noel)"),
        ["NATAL NA NEVE"] = ("SNOWY CHRISTMAS", "NAVIDAD NEVADA"),
        ["NOITE FELIZ"] = ("SILENT NIGHT", "NOCHE DE PAZ"),

        // ---------- Verão ----------
        ["É VERÃO!"] = ("IT'S SUMMER!", "¡ES VERANO!"),
        ["pegue os cocos"] = ("grab the coconuts", "atrapa los cocos"),
        ["JIPE DA PRAIA  {0}/{1} COCOS\n<size=75%>VERÃO: {2}</size>"] = ("BEACH JEEP  {0}/{1} COCONUTS\n<size=75%>SUMMER: {2}</size>", "JEEP PLAYERO  {0}/{1} COCOS\n<size=75%>VERANO: {2}</size>"),
        ["JIPE DA PRAIA CONQUISTADO!\n<size=75%>VERÃO: {0}</size>"] = ("BEACH JEEP WON!\n<size=75%>SUMMER: {0}</size>", "¡JEEP PLAYERO GANADO!\n<size=75%>VERANO: {0}</size>"),
        ["<size=70%>EVENTO DE VERÃO\n{0}/{1} COCOS</size>"] = ("<size=70%>SUMMER EVENT\n{0}/{1} COCONUTS</size>", "<size=70%>EVENTO DE VERANO\n{0}/{1} COCOS</size>"),
        ["<size=70%>EXCLUSIVO DO VERÃO</size>"] = ("<size=70%>SUMMER EXCLUSIVE</size>", "<size=70%>EXCLUSIVO DE VERANO</size>"),
        ["JIPE DA PRAIA LIBERADO NA GARAGEM!"] = ("BEACH JEEP UNLOCKED IN THE GARAGE!", "¡JEEP PLAYERO DESBLOQUEADO!"),
        ["+{0} cocos"] = ("+{0} coconuts", "+{0} cocos"),
        ["+{0} cocos   ({1}/{2} para o Jipe da Praia)"] = ("+{0} coconuts   ({1}/{2} for the Beach Jeep)", "+{0} cocos   ({1}/{2} para el Jeep Playero)"),
        ["Faltam {0} cocos para o Jipe da Praia!"] = ("{0} coconuts left for the Beach Jeep!", "¡Faltan {0} cocos para el Jeep Playero!"),
        ["PRAIA"] = ("BEACH", "PLAYA"),
        ["PÔR DO SOL"] = ("SUNSET", "ATARDECER"),
        ["LUAU"] = ("BEACH NIGHT", "NOCHE DE PLAYA"),
        ["Jipe da Praia"] = ("Beach Jeep", "Jeep Playero"),

        // ---------- Loja ----------
        ["SEM ANÚNCIOS"] = ("NO ADS", "SIN ANUNCIOS"),
        ["Tira o banner e os anúncios entre partidas.\nVídeos com prêmio continuam opcionais."] =
            ("Removes the banner and the ads between runs.\nReward videos stay optional.", "Quita el banner y los anuncios entre partidas.\nLos videos con premio siguen siendo opcionales."),
        ["PACOTE INICIAL"] = ("STARTER PACK", "PAQUETE INICIAL"),
        ["+3000 moedas para comprar\ncarros e melhorias agora."] = ("+3000 coins to buy\ncars and upgrades now.", "+3000 monedas para comprar\nautos y mejoras ahora."),
        ["+{0} MOEDAS!"] = ("+{0} COINS!", "¡+{0} MONEDAS!"),
        ["PACOTES DE MOEDAS"] = ("COIN PACKS", "PAQUETES DE MONEDAS"),
        ["MOEDAS"] = ("COINS", "MONEDAS"),
        ["RESTAURAR COMPRAS"] = ("RESTORE PURCHASES", "RESTAURAR COMPRAS"),
        ["COMPRADO"] = ("OWNED", "COMPRADO"),
        ["Abrindo a loja..."] = ("Opening the store...", "Abriendo la tienda..."),
        ["Compra concluída. Obrigado!"] = ("Purchase complete. Thank you!", "Compra completada. ¡Gracias!"),
        ["Compra não concluída."] = ("Purchase not completed.", "Compra no completada."),
        ["Compras restauradas."] = ("Purchases restored.", "Compras restauradas."),
        ["MAIS VENDIDO"] = ("BEST SELLER", "MÁS VENDIDO"),
        ["MELHOR VALOR"] = ("BEST VALUE", "MEJOR VALOR"),

        // ---------- Melhorias ----------
        ["NITRO"] = ("NITRO", "NITRO"),
        ["ÍMÃ"] = ("MAGNET", "IMÁN"),
        ["ESCUDO"] = ("SHIELD", "ESCUDO"),
        ["MELHORAR"] = ("UPGRADE", "MEJORAR"),
        ["MELHORAR {0}"] = ("UPGRADE {0}", "MEJORAR {0}"),
        ["MÁXIMO"] = ("MAX", "MÁXIMO"),
        ["{0} (máximo)"] = ("{0} (max)", "{0} (máximo)"),
        ["{0:0.0}s de nitro"] = ("{0:0.0}s of nitro", "{0:0.0}s de nitro"),
        ["{0:0}s de ímã"] = ("{0:0}s of magnet", "{0:0}s de imán"),
        ["aguenta 1 batida"] = ("takes 1 crash", "aguanta 1 choque"),
        ["aguenta uma batida"] = ("takes one crash", "aguanta un choque"),
        ["aguenta {0} batidas"] = ("takes {0} crashes", "aguanta {0} choques"),

        // ---------- Corrida ----------
        ["TOQUE PARA COMEÇAR"] = ("TAP TO START", "TOCA PARA EMPEZAR"),
        ["DESLIZE PARA TROCAR DE FAIXA\n<color=#FFD633>DESVIE EM CIMA DA HORA = RASPÃO</color>\n<color=#5AD8FF>DESLIZE PARA CIMA = NITRO</color>"] =
            ("SWIPE TO CHANGE LANES\n<color=#FFD633>DODGE AT THE LAST SECOND = NEAR MISS</color>\n<color=#5AD8FF>SWIPE UP = NITRO</color>",
             "DESLIZA PARA CAMBIAR DE CARRIL\n<color=#FFD633>ESQUIVA AL ÚLTIMO SEGUNDO = ROCE</color>\n<color=#5AD8FF>DESLIZA HACIA ARRIBA = NITRO</color>"),
        ["GARAGEM"] = ("GARAGE", "GARAJE"),
        ["RASPÃO!"] = ("NEAR MISS!", "¡ROCE!"),
        ["TIROU TINTA!"] = ("PAINT SCRAPED!", "¡SACASTE PINTURA!"),
        ["NITRO PRONTO!"] = ("NITRO READY!", "¡NITRO LISTO!"),
        ["NITRO PRONTO"] = ("NITRO READY", "NITRO LISTO"),
        ["NITRO!"] = ("NITRO!", "¡NITRO!"),
        ["deslize para cima"] = ("swipe up", "desliza hacia arriba"),
        ["ÍMÃ!"] = ("MAGNET!", "¡IMÁN!"),
        ["puxa as moedas"] = ("pulls the coins", "atrae las monedas"),
        ["ESCUDO!"] = ("SHIELD!", "¡ESCUDO!"),
        ["ESCUDO SALVOU!"] = ("SHIELD SAVED YOU!", "¡EL ESCUDO TE SALVÓ!"),
        ["ESCUDO x{0}"] = ("SHIELD x{0}", "ESCUDO x{0}"),
        ["ÍMÃ {0}s"] = ("MAGNET {0}s", "IMÁN {0}s"),
        ["BOOM!"] = ("BOOM!", "¡BUM!"),
        ["BOA!"] = ("NICE!", "¡BIEN!"),
        ["IRADO!"] = ("AWESOME!", "¡GENIAL!"),
        ["INSANO!"] = ("INSANE!", "¡INSANO!"),
        ["LENDÁRIO!"] = ("LEGENDARY!", "¡LEGENDARIO!"),
        ["IMPARÁVEL!"] = ("UNSTOPPABLE!", "¡IMPARABLE!"),
        ["PAUSADO"] = ("PAUSED", "PAUSA"),
        ["CONTINUAR"] = ("RESUME", "CONTINUAR"),
        ["REINICIAR"] = ("RESTART", "REINICIAR"),
        ["SOM: LIGADO"] = ("SOUND: ON", "SONIDO: SÍ"),
        ["SOM: DESLIGADO"] = ("SOUND: OFF", "SONIDO: NO"),
        ["MÚSICA: LIGADA"] = ("MUSIC: ON", "MÚSICA: SÍ"),
        ["MÚSICA: DESLIGADA"] = ("MUSIC: OFF", "MÚSICA: NO"),
        ["OPÇÕES"] = ("OPTIONS", "OPCIONES"),
        ["VIBRAÇÃO: LIGADA"] = ("VIBRATION: ON", "VIBRACIÓN: SÍ"),
        ["VIBRAÇÃO: DESLIGADA"] = ("VIBRATION: OFF", "VIBRACIÓN: NO"),
        ["PRIVACIDADE"] = ("PRIVACY", "PRIVACIDAD"),
        ["BATEU!"] = ("CRASHED!", "¡CHOCASTE!"),
        ["NOVO RECORDE!"] = ("NEW RECORD!", "¡NUEVO RÉCORD!"),
        ["+{0} moedas"] = ("+{0} coins", "+{0} monedas"),
        ["{0:N0} m   |   {1} raspões   |   combo x{2:0.#}"] = ("{0:N0} m   |   {1} near misses   |   combo x{2:0.#}", "{0:N0} m   |   {1} roces   |   combo x{2:0.#}"),
        ["CONTINUAR (VÍDEO)"] = ("CONTINUE (VIDEO)", "CONTINUAR (VIDEO)"),
        ["DOBRAR MOEDAS (VÍDEO)"] = ("DOUBLE COINS (VIDEO)", "DUPLICAR MONEDAS (VIDEO)"),
        ["JOGAR DE NOVO"] = ("PLAY AGAIN", "JUGAR DE NUEVO"),
        ["DESAFIAR"] = ("CHALLENGE", "DESAFIAR"),
        ["MISSÃO CONCLUÍDA! RESGATE NA GARAGEM"] = ("MISSION COMPLETE! CLAIM IT IN THE GARAGE", "¡MISIÓN CUMPLIDA! RECÓGELA EN EL GARAJE"),
        ["Fiz {0:N0} pontos na {1} do Tira Tinta! Consegue me passar? {2}"] =
            ("I scored {0:N0} points on {1} in Tira Tinta! Can you beat me? {2}", "¡Hice {0:N0} puntos en {1} en Tira Tinta! ¿Puedes superarme? {2}"),

        // ---------- Notificações ----------
        ["Lembretes"] = ("Reminders", "Recordatorios"),
        ["Recompensa diária, baú grátis e eventos"] = ("Daily reward, free chest and events", "Recompensa diaria, cofre gratis y eventos"),
        ["Recompensa diária pronta! 🎁"] = ("Daily reward ready! 🎁", "¡Recompensa diaria lista! 🎁"),
        ["Hoje é o dia 7: o carro {0} te espera!"] = ("Today is day 7: the {0} is waiting for you!", "¡Hoy es el día 7: el auto {0} te espera!"),
        ["Dia {0} do calendário: venha pegar suas moedas."] = ("Calendar day {0}: come grab your coins.", "Día {0} del calendario: ven por tus monedas."),
        ["Faltam {0} presentes para a Picape do Noel!"] = ("{0} gifts left for Santa's Pickup!", "¡Faltan {0} regalos para la Camioneta de Papá Noel!"),
        ["Baú grátis liberado!"] = ("Free chest unlocked!", "¡Cofre gratis disponible!"),
        ["Abra agora e ganhe moedas para o próximo carro."] = ("Open it now and earn coins for your next car.", "Ábrelo ahora y gana monedas para tu próximo auto."),
        ["O trânsito está te esperando 🏁"] = ("Traffic is waiting for you 🏁", "El tráfico te espera 🏁"),
        ["Seu recorde é {0:N0}. Consegue passar hoje?"] = ("Your best is {0:N0}. Can you beat it today?", "Tu récord es {0:N0}. ¿Lo superas hoy?"),
        ["Faça raspões e acelere com nitro!"] = ("Make near misses and boost with nitro!", "¡Haz roces y acelera con nitro!"),

        // ---------- Pistas e paisagens ----------
        ["RODOVIA"] = ("HIGHWAY", "CARRETERA"),
        ["CIDADE"] = ("CITY", "CIUDAD"),
        ["PISTA: RODOVIA"] = ("TRACK: HIGHWAY", "PISTA: CARRETERA"),
        ["CAMPO"] = ("COUNTRYSIDE", "CAMPO"),
        ["DESERTO"] = ("DESERT", "DESIERTO"),
        ["NEVE"] = ("SNOW", "NIEVE"),
        ["NOITE"] = ("NIGHT", "NOCHE"),
        ["ENTARDECER"] = ("SUNSET", "ATARDECER"),
        ["CIDADE À NOITE"] = ("CITY AT NIGHT", "CIUDAD DE NOCHE"),

        // ---------- Largada, eventos e boas-vindas ----------
        ["TURBINE A LARGADA   <color=#FFD633>(você tem {0:N0} moedas)</color>"] = ("BOOST YOUR START   <color=#FFD633>(you have {0:N0} coins)</color>", "MEJORA TU SALIDA   <color=#FFD633>(tienes {0:N0} monedas)</color>"),
        ["TURBO"] = ("TURBO", "TURBO"),
        ["ATIVO!"] = ("ACTIVE!", "¡ACTIVO!"),
        ["moedas"] = ("coins", "monedas"),
        ["MOEDAS INSUFICIENTES"] = ("NOT ENOUGH COINS", "MONEDAS INSUFICIENTES"),
        ["LARGADA TURBO!"] = ("TURBO START!", "¡SALIDA TURBO!"),
        ["HORA DO RUSH!"] = ("RUSH HOUR!", "¡HORA PICO!"),
        ["trânsito pesado = pontos x2"] = ("heavy traffic = points x2", "tráfico pesado = puntos x2"),
        ["CHUVA DE MOEDAS!"] = ("COIN RAIN!", "¡LLUVIA DE MONEDAS!"),
        ["NOITE!"] = ("NIGHT!", "¡NOCHE!"),
        ["pegue tudo!"] = ("grab them all!", "¡agárralas todas!"),
        ["pontos x1,5 no escuro"] = ("points x1.5 in the dark", "puntos x1,5 en la oscuridad"),
        ["RUSH {0}s"] = ("RUSH {0}s", "PICO {0}s"),
        ["MOEDAS {0}s"] = ("COINS {0}s", "MONEDAS {0}s"),
        ["NOITE {0}s"] = ("NIGHT {0}s", "NOCHE {0}s"),
        ["+{0} DE BOAS-VINDAS!"] = ("+{0} WELCOME GIFT!", "¡+{0} DE BIENVENIDA!"),

        // ---------- Carros ----------
        ["Esportivo Neon"] = ("Neon Sport", "Deportivo Neón"),
        ["Monster Polícia"] = ("Police Monster", "Monster Policía"),
        ["Corrida"] = ("Racer", "Carreras"),
        ["Monster Esportivo"] = ("Sport Monster", "Monster Deportivo"),
        ["Viatura"] = ("Patrol Car", "Patrulla"),
        ["Super Viatura"] = ("Super Patrol", "Súper Patrulla"),
        ["Hatch"] = ("Hatchback", "Hatchback"),
        ["Clássico"] = ("Classic", "Clásico"),
        ["Picape"] = ("Pickup", "Camioneta"),
        ["Van"] = ("Van", "Furgoneta"),
        ["Muscle"] = ("Muscle", "Muscle"),
        ["Patrulha"] = ("Cruiser", "Patrullero"),
        ["Esportivo GT"] = ("GT Sport", "Deportivo GT"),
        ["Monster"] = ("Monster", "Monster"),
        ["Blindado"] = ("Armored", "Blindado"),
        ["Muscle Laranja"] = ("Orange Muscle", "Muscle Naranja"),
        ["Muscle Noturno"] = ("Night Muscle", "Muscle Nocturno"),
        ["Jipe"] = ("Jeep", "Jeep"),
        ["Clássico Azul"] = ("Blue Classic", "Clásico Azul"),
        ["GT Turbo"] = ("GT Turbo", "GT Turbo"),
        ["Hyper GT"] = ("Hyper GT", "Hyper GT"),
        ["Super V12"] = ("Super V12", "Súper V12"),
        ["Fórmula"] = ("Formula", "Fórmula"),
        ["Picape do Noel"] = ("Santa's Pickup", "Camioneta de Papá Noel"),
        ["Lenda Dourada"] = ("Golden Legend", "Leyenda Dorada"),
    };
}
