#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SinisterSetupManager
{
    /// <summary>
    /// Uma entrada do catalogo: o nome OFICIAL da pasta iRacing + todos os apelidos
    /// que podem aparecer em nome de arquivo de setup.
    /// </summary>
    public sealed class ContentEntry
    {
        public string Oficial { get; set; } = "";
        public List<string> Aliases { get; set; } = new List<string>();
    }

    public class DetectionCatalog
    {
        /// <summary>
        /// Suba este numero sempre que mexer no catalogo embutido.
        /// Se o catalog.json salvo tiver versao menor, o catalogo do codigo
        /// volta a valer e o json vira apenas "acrescimo do usuario".
        /// Era este o motivo de "adicionei indianapolis e nao mudou nada":
        /// o catalog.json antigo SUBSTITUIA o catalogo do codigo inteiro.
        /// </summary>
        public const int CatalogoVersao = 3;

        private readonly string _catalogPath;

        public Dictionary<string, string> CarrosMap = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> PistasMap = new(StringComparer.OrdinalIgnoreCase);

        // Apenas o que o usuario cadastrou a mao / importou da instalacao.
        public Dictionary<string, string> CarrosUsuario = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> PistasUsuario = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Alias que apontam para mais de um oficial (ex.: "mustang" serve para o
        /// fordmustanggt3 e para o stockcars\fordmustang2019). O mapa plano guarda
        /// so um deles, entao registramos o conflito aqui para o motor marcar AMBIGUO
        /// em vez de escolher em silencio.
        /// </summary>
        public Dictionary<string, List<string>> CarrosConflitantes = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<string>> PistasConflitantes = new(StringComparer.OrdinalIgnoreCase);

        public event Action CatalogoAlterado;

        public DetectionCatalog()
        {
            _catalogPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "catalog.json");
            CarregarCatalog();
        }

        private static ContentEntry E(string oficial, params string[] aliases)
            => new ContentEntry { Oficial = oficial, Aliases = aliases.ToList() };

        // =====================================================================
        // CARROS - nome da pasta em Documentos\iRacing\setups
        // =====================================================================
        public static readonly List<ContentEntry> CarrosPadrao = new()
        {
            E("bmwm4gt3", "M4GT3", "BMW M4 GT3", "m4", "bmwm4", "m4gt3evo", "bmwgt3"),
            E("ferrari296gt3", "F296", "fgt3", "Ferrari 296 GT3", "296", "296gt3", "ferrari296"),
            E("porsche992rgt3", "992R", "992gt3r", "992rgt3", "Porsche 911 GT3 R (992)", "992", "992gt3", "porschegt3r"),
            E("lamborghinievogt3", "LGT3", "Lamborghini Huracán GT3 EVO", "lambo", "huracan", "huracanevo"),
            E("mercedesamgevogt3", "MercGT3", "Mercedes-AMG GT3 EVO", "Mercedes-AMG GT3 2020", "amgevogt3", "mercedesevogt3", "mgt3", "merc", "amgt3", "amggt3", "mercedesgt3", "mercgt3"),
            E("chevyvettez06rgt3", "Z06", "Chevrolet Corvette Z06 GT3.R", "z06gt3", "corvettegt3", "vettegt3", "zo6", "c8r"),
            E("fordmustanggt3", "MustangGT3", "Ford Mustang GT3", "FordGT3", "fmgt3", "mustang"),
            E("mclaren720sgt3", "720S", "720gt3", "720sgt3", "McLaren 720S GT3 EVO", "mclarengt3", "720sgt3"),
            E("amvantageevogt3", "AMRGT3", "Aston Martin Vantage GT3 EVO", "Aston", "vantagegt3", "amrvantage"),
            E("acuransxevo22gt3", "NSX", "Acura NSX GT3 EVO 22", "nsxgt3", "acuransx"),
            E("dallarap217", "P217", "lmp2", "p217", "dallara217"),
            E("cadillacvseriesrgtp", "CV.R", "caddygtp", "cvr", "Cadillac V-Series.R GTP", "CadillacGTP", "cadillacvseriesgtp", "vseriesr", "cadillacgtp", "caddy"),
            E("porsche963gtp", "963GTP", "Porsche 963 GTP", "963", "porsche963"),
            E("bmwlmdh", "BMWGTP", "BMW M Hybrid V8", "mhybrid", "bmwmhybrid", "bmwhybridv8"),
            E("ferrari499p", "499P", "Ferrari 499P", "499", "ferrari499"),
            E("acuraarx06gtp", "ARX06", "Acura ARX-06 GTP", "arx06", "acuraarx"),
            E("nissangtpzxt", "Nissan GTP ZXT"),
            E("audir8lmsevo2gt3", "R8EVOII", "Audi R8 LMS EVO II GT3", "R8", "audigt3", "r8lms", "r8evo2"),
            E("bmwm4gt4", "M4GT4", "BMW M4 F82 GT4 - 2018"),
            E("bmwm4evogt4", "G82", "BMW M4 G82 GT4", "g82evo"),
            E("bmwm8gte", "M8GTE", "BMW M8 GTE", "BMWGTE"),
            E("fordgt2017", "FORDGTE", "Ford GTE"),
            E("porsche991rsr", "RSRGTE", "Porsche 911 RSR"),
            E("c8rvettegte", "GTE_C8", "C8", "C8R", "Chevrolet Corvette C8.R GTE"),
            E("porsche718gt4", "718GT4", "Porsche 718 Cayman GT4 Clubsport MR"),
            E("mercedesamggt4", "MercGT4", "Mercedes-AMG GT4"),
            E("fordmustanggt4", "FordGT4", "Ford Mustang GT4"),
            E("amvantagegt4", "AMRGT4", "Aston Martin Vantage GT4"),
            E("mclaren570sgt4", "570S", "McLaren 570S GT4"),
            E("porsche9922cup", "PCUP", "Porsche 911 Cup (992.2)", "9922cup", "pc9922", "pc992", "pcup992", "porschecup", "cupcar"),
            E("superformulasf23\\toyota", "SF23", "Super Formula SF23 - Toyota", "SF"),
            E("superformulasf23\\honda", "SFHonda", "Super Formula SF23 - Honda", "SF"),
            E("dallaraf3", "F3", "Dallara F3"),
            E("dallarair18", "IR18", "Dallara IR18", "ir18", "indycar18"),
            E("dallarair01", "IR01", "Dallara iR-01"),
            E("dallarail15", "IL15", "Dallara IL-15 (INDY NXT)", "il15", "indynxt"),
            E("audir18", "R18", "Audi R18"),
            E("ligierjsp320", "LMP3", "Ligier JS P320", "ligier", "jsp320"),
            E("porsche919", "P919", "Porsche 919"),
            E("porschemissionr", "MissionR", "Porsche Mission R"),
            E("formulair04", "F4", "FIA F4"),
            E("formularenault20", "FR2.0", "Formula Renault 2.0"),
            E("formularenault35", "FR3.5", "Formula Renault 3.5"),
            E("rt2000", "SkipBarber", "Skip Barber Formula 2000"),
            E("formulavee", "Formula Vee"),
            E("usf2000usf17", "USF2000", "USF 2000"),
            E("formulamazda", "ProMazda", "Pro Mazda"),
            E("indypropm18", "IndyPro2000", "Indy Pro 2000 PM-18"),
            E("williamsfw31", "FW31", "Williams FW31"),
            E("mclarenmp430", "MP430", "McLaren MP4-30"),
            E("lotus49", "Lotus 49"),
            E("lotus79", "Lotus 79"),
            E("toyotagr86", "GR86", "Toyota GR86", "gr86", "toyota86"),
            E("hondacivictyper", "Civic", "Honda Civic Type R TCR", "civictcr", "hondacivic", "honda"),
            E("hyundaielantracn7", "ElantraN", "Hyundai Elantra N TCR", "elantra", "elantratcr"),
            E("hyundaivelostern", "VelosterN", "Hyundai Veloster N TCR", "veloster", "velostertcr"),
            E("stockcars\\camarozl12018", "Camaro"),
            E("stockcars\\fordmustang2022", "NASCAR Mustang", "nascarmustang", "cupmustang", "fordmustang2019", "fordmustang2022"),
            E("stockcars\\toyotacamry", "Camry"),
            E("kiaoptima", "Kia Optima"),
            E("solstice", "Pontiac Solstice"),
            E("vwbeetlegrc", "Beetle", "VW Beetle"),
            E("jettatdi", "Jetta", "VW Jetta TDI Cup"),
            E("subaruwrxsti", "Subaru", "Subaru WRX STI"),
            E("bmwm2csr", "M2CSR", "BMW M2 CSR", "m2cs"),
            E("c6r", "Chevrolet Corvette C6.R GT1"),
            E("astonmartin\\dbr9", "DBR9", "Aston Martin DBR9 GT1"),
            E("audi90gto", "90GTO", "Audi 90 GTO"),
            E("cadillacctsvr", "CTS-V", "Cadillac CTS-V Racecar"),
            E("c7vettedp", "C7DP", "Chevrolet Corvette C7 Daytona Prototype"),
            E("ferrari296challenge", "296Challenge", "Ferrari 296 Challenge"),
            E("ferrarievogt3", "488EVO", "Ferrari 488 GT3 Evo 2020", "488gt3evo", "488evo2020"),
            E("ferrari488gte", "488GTE", "Ferrari 488 GTE", "ferrarigte"),
            E("crosscartn11", "CrossCar", "FIA Cross Car"),
            E("mercedesw12", "W12", "Mercedes-AMG W12 E Performance"),
            E("mercedesw13", "W13", "Mercedes-AMG W13 E Performance"),
            E("mx5\\mx52016", "ADVMX5", "MX-5", "Global Mazda MX-5 Cup"),
            E("raygr22", "FF1600", "Ray FF1600"),
            E("renaultcliocup", "Clio", "Renault Clio"),
            E("specracer", "SCCA Spec Racer Ford"),
            E("radical\\sr8", "RadicalSR8", "Radical SR8"),
            E("radicalsr10", "RadicalSR10", "Radical SR10"),
            E("rufrt12r\\track", "RufRT12", "Ruf RT 12R Track"),
            E("fr500s", "Ford Mustang FR500S"),
            E("fordgt", "GT", "Ford GT GT2"),
            E("fordfiestarswrc", "Fiesta", "Ford Fiesta RS WRC"),
            E("hpdarx01c", "ARX01c", "HPD ARX-01c"),
            E("sprint", "sprintcar", "dirtsprintcar"),   // "sprint" sozinho e formato de corrida
            E("stockcarbrasil\\cruze", "Cruze", "Stock Car Pro Series Chevrolet Cruze"),
            E("stockcarbrasil\\corolla", "Corolla", "Stock Car Pro Series Toyota Corolla"),
            E("supercars\\fordmustanggen3", "MustangGen3", "Supercars Ford Mustang Gen 3"),
            E("v8supercars\\holden2019", "HoldenZB", "Supercars Holden ZB Commodore"),
            E("audirs3lms", "TCR", "Audi RS3 LMS TCR", "rs3", "audirs3", "rs3lms"),
            E("latemodel2023", "Late Model Stock 2023", "latemodel2023"),
            E("superlatemodel", "Super Late Model"),
            E("legends\\ford34c", "Legends", "Legends Ford '34 Coupe"),
            E("streetstock", "Street Stock"),
            // --- Conferidos contra a pasta cars\ da instalacao do Rene ---
            E("amvalkyriegtp", "Valkyrie", "Aston Martin Valkyrie", "amvalkyrie", "amrv"),
            E("audir8gt3", "Audi R8 LMS GT3", "r8gt3"),
            E("audirs3lmsgen2", "Audi RS3 LMS Gen2", "rs3gen2"),
            E("bmwm2g87", "BMW M2 G87", "m2g87"),
            E("bmwz4gt3", "BMW Z4 GT3", "z4gt3"),
            E("caterham", "Caterham", "Caterham Seven 620R"),
            E("dallara", "Dallara"),
            E("dallaradw12", "Dallara DW12", "dw12"),
            E("euronascar", "EuroNASCAR"),
            E("ferrari488gt3", "Ferrari 488 GT3", "488gt3"),
            E("fordv8sc", "Ford V8 Supercar", "fordv8supercar"),
            E("latemodel", "Late Model"),
            E("mclarenmp4", "McLaren MP4", "mp4"),
            E("mercedesamggt3", "Mercedes-AMG GT3 2016", "amggt32016"),
            E("ministock", "Mini Stock"),
            E("porsche911cup", "Porsche 911 Cup", "911cup"),
            E("porsche911rgt3", "Porsche 911 GT3 R", "911rgt3"),
            E("porsche992cup", "Porsche 911 Cup (992)", "992cup", "pcup"),
            E("protrucks", "Pro Trucks", "protruck"),
            E("radical", "Radical"),
            E("rileydp", "Riley Daytona Prototype", "riley"),
            E("safety", "Safety Car", "pacecar"),
            E("skmodified", "SK Modified"),
            E("srx", "SRX"),
            E("stockcars2", "NASCAR Next Gen", "nextgen", "cupnextgen", "ngcup", "nascarcup"),
            E("superformulalights324", "Super Formula Lights", "sflights", "sfl324", "sfl"),
            E("trucks", "NASCAR Trucks", "truckseries"),
            E("dirtlatemodel", "Dirt Late Model"),
            E("dirtmicrosprint", "Dirt Micro Sprint"),
            E("dirtmidget", "Dirt Midget"),
            E("dirtministock", "Dirt Mini Stock"),
            E("dirtmodified", "Dirt Modified"),
            E("dirtsprint", "Dirt Sprint"),
            E("dirtstreetstock", "Dirt Street Stock"),
            E("dirtumpmod", "Dirt UMP Modified", "umpmod"),
            E("silvercrown", "Silver Crown")
        };

        // =====================================================================
        // PISTAS - nome da pasta de pista do iRacing (minusculo, sem config)
        // =====================================================================
        public static readonly List<ContentEntry> PistasPadrao = new()
        {
            // --- Enduro / road internacionais ---
            E("daytona", "Daytona", "Daytona International Speedway", "daytonaroad", "daytonaoval", "daytona24", "rolex24", "roar", "dis", "daytona500"),
            E("sebring", "Sebring", "Sebring International Raceway", "sebring12", "sir"),
            E("watkinsglen", "WatkinsGlen", "Watkins Glen International", "wgi", "watkins", "glen", "watkinscup", "watkinsboot"),
            E("roadatlanta", "RoadAtlanta", "Road Atlanta", "rdatlanta", "petit", "roadatlantafull", "petitlemans", "petitlm"),
            E("lagunaseca", "LagunaSeca", "Laguna Seca", "laguna", "WeatherTech Raceway Laguna Seca", "wtrls", "monterey"),
            E("limerock", "LimeRock", "Lime Rock Park", "lrp"),
            E("midohio", "MidOhio", "Mid-Ohio Sports Car Course", "midohiofull"),
            E("roadamerica", "RoadAmerica", "Road America", "roadam", "rdamerica", "ramer", "elkhart", "roadamericafull"),
            E("barber", "Barber", "Barber Motorsports Park"),
            E("virginia", "Virginia", "Virginia International Raceway", "vir", "virginiafull"),
            E("summit", "SummitPoint", "Summit Point Raceway", "summitpoint"),
            E("cota", "COTA", "Circuit of the Americas", "austin", "cotawest", "cotaeast"),
            E("irp", "IRP", "Lucas Oil Raceway", "indianapolisraceway", "lucasoilraceway"),
            E("indianapolis", "Indianapolis", "Indianapolis Motor Speedway", "indy", "ims", "indyoval", "indyroad", "indygp", "brickyard", "indy6h"),
            E("charlotte", "Charlotte", "Charlotte Motor Speedway", "cms", "roval", "charlotteroval"),
            E("sonoma", "Sonoma", "Sonoma Raceway", "sears", "infineon"),
            E("portland", "Portland", "Portland International Raceway"),
            E("longbeach", "LongBeach", "Long Beach Street Circuit", "Long Beach"),
            E("stpete", "StPete", "St. Petersburg", "saintpetersburg"),
            E("belleisle", "BelleIsle", "Detroit Grand Prix", "detroit", "bellisle", "detroitgp"),
            E("mosport", "Mosport", "Canadian Tire Motorsports Park", "ctmp"),
            E("montreal", "Montreal", "Circuit Gilles Villeneuve", "gilles", "villeneuve"),
            E("mexicocity", "MexicoCity", "Autodromo Hermanos Rodriguez", "hermanosrodriguez", "mexico"),
            E("interlagos", "Interlagos", "Autodromo Jose Carlos Pace", "jcp"),
            E("velocitta", "Velocitta", "Autodromo Velo Citta"),
            E("galvez", "Galvez", "Oscar y Juan Galvez", "buenosaires"),
            E("miami", "Miami", "Miami International Autodrome"),

            // --- Europa ---
            E("lemans", "LeMans", "Circuit des 24 Heures du Mans", "lasarthe", "24hlemans", "majors24"),
            E("spa", "Spa", "Circuit de Spa-Francorchamps", "francorchamps", "spafrancorchamps", "spaclassic", "spagp", "spa24h", "spa24", "24hspa"),
            E("monza", "Monza", "Autodromo Nazionale Monza", "monzaclassic"),
            E("imola", "Imola", "Autodromo Internazionale Enzo e Dino Ferrari"),
            E("mugello", "Mugello", "Autodromo Internazionale del Mugello"),
            E("misano", "Misano", "Misano World Circuit"),
            E("vallelunga", "Vallelunga", "Autodromo Vallelunga"),
            E("nurburgring", "Nurburgring", "Nurburgring Grand-Prix-Strecke", "nurburgringgp", "nurburgringclassic"),
            E("nurburgring_combined", "Nordschleife", "nordschleife", "nurburgringcombined", "24hnurburgring", "nords", "n24", "n24h", "nurburgring24", "nords24", "nordslong", "nordsshort", "nec", "necw1", "necw2", "necw3", "necw4", "necw5", "necw6", "necw7", "necw8"),
            E("hockenheim", "Hockenheim", "Hockenheimring Baden-Wurttemberg", "hocke"),
            E("oschersleben", "Oschersleben", "Motorsport Arena Oschersleben"),
            E("zolder", "Zolder", "Circuit Zolder"),
            E("zandvoort", "Zandvoort", "Circuit Zandvoort", "cmz"),
            E("spielberg", "Spielberg", "RedBullRing", "Red Bull Ring", "rbr", "a1ring"),
            E("silverstone", "Silverstone", "Silverstone Circuit", "silverstoneclassic"),
            E("brandshatch", "BrandsHatch", "Brands Hatch Circuit", "brands", "brandsgp", "brandsindy"),
            E("donington", "Donington", "Donington Park Racing Circuit", "doningtongp", "donningtongp", "donnington"),
            E("oulton", "Oulton", "Oulton Park", "oultonpark", "oultonintl"),
            E("snetterton", "Snetterton", "Snetterton Circuit", "snet200"),
            E("cadwell", "Cadwell", "Cadwell Park", "cadwellpark"),
            E("knockhill", "Knockhill", "Knockhill Racing Circuit"),
            E("barcelona", "Barcelona", "Circuit de Barcelona Catalunya", "catalunya", "montmelo"),
            E("jerez", "Jerez", "Circuito de Jerez"),
            E("motorland", "Motorland", "Motorland Aragon", "aragon"),
            E("navarra", "Navarra", "Circuito de Navarra"),
            E("algarve", "Algarve", "Algarve International Circuit", "portimao", "aic"),
            E("estoril", "Estoril", "Circuito do Estoril"),
            E("magnycours", "MagnyCours", "Circuit de Nevers Magny-Cours"),
            E("paulricard", "PaulRicard", "Circuit Paul Ricard", "lecastellet"),
            E("ledenon", "Ledenon", "Circuit de Ledenon"),
            E("rudskogen", "Rudskogen", "Rudskogen Motorsenter"),
            E("valencia", "Valencia", "Circuit Ricardo Tormo"),
            E("istanbul", "Istanbul", "Istanbul Park"),
            E("kyalami", "Kyalami", "Kyalami Grand Prix Circuit"),
            E("hungaroring", "Hungaroring", "Hungaroring"),
            E("sachsenring", "Sachsenring", "Sachsenring"),
            E("thebend", "TheBend", "The Bend Motorsport Park", "bend"),

            // --- Asia / Oceania ---
            E("suzuka", "Suzuka", "Suzuka International Racing Course"),
            E("fuji", "Fuji", "Fuji International Speedway", "fsw"),
            E("twinring", "Motegi", "Mobility Resort Motegi", "motegi", "motegigp", "motegioval", "twinringmotegi"),
            E("okayama", "Okayama", "Okayama International Circuit", "aida"),
            E("tsukuba", "Tsukuba", "Tsukuba Circuit"),
            E("sugo", "Sugo", "Sportsland Sugo"),
            E("autopolis", "Autopolis", "Autopolis International Racing Course"),
            E("shanghai", "Shanghai", "Shanghai International Circuit"),
            E("bathurst", "Bathurst", "Mount Panorama Circuit", "mountpanorama", "panorama"),
            E("phillipisland", "PhillipIsland", "Phillip Island", "phillip"),
            E("sandown", "Sandown", "Sandown International Raceway"),
            E("winton", "Winton", "Winton Motor Raceway"),
            E("symmons", "Symmons", "Symmons Plains", "symmonsplains"),
            E("adelaide", "Adelaide", "Adelaide Street Circuit"),
            E("oran", "OranPark", "Oran Park Raceway", "oranpark"),
            E("sydney", "Sydney", "Sydney Motorsport Park", "easterncreek"),

            // --- Ovais ---
            E("atlanta", "Atlanta", "Atlanta Motor Speedway", "ams"),
            E("michigan", "Michigan", "Michigan International Speedway", "mis"),
            E("pocono", "Pocono", "Pocono Raceway"),
            E("california", "California", "Auto Club Speedway", "autoclub", "fontana"),
            E("vegas", "LasVegas", "Las Vegas Motor Speedway", "lvms"),
            E("phoenix", "Phoenix", "Phoenix Raceway", "ism"),
            E("texas", "Texas", "Texas Motor Speedway", "tms"),
            E("talladega", "Talladega", "Talladega Superspeedway", "dega"),
            E("bristol", "Bristol", "Bristol Motor Speedway", "bms"),
            E("martinsville", "Martinsville", "Martinsville Speedway"),
            E("richmond", "Richmond", "Richmond Raceway"),
            E("dover", "Dover", "Dover Motor Speedway", "monstermile"),
            E("kansas", "Kansas", "Kansas Speedway"),
            E("kentucky", "Kentucky", "Kentucky Speedway"),
            E("newhampshire", "NewHampshire", "New Hampshire Motor Speedway", "loudon", "nhms"),
            E("iowa", "Iowa", "Iowa Speedway"),
            E("chicagoland", "Chicagoland", "Chicagoland Speedway", "chicago"),
            E("nashville", "Nashville Fairgrounds", "nashvillefairgrounds", "fairgrounds"),
            E("nashvilless", "Nashville Superspeedway", "nashvillesuper", "nashvillespeedway"),
            E("homestead", "Homestead", "Homestead-Miami Speedway", "hms"),
            E("darlington", "Darlington", "Darlington Raceway"),
            E("northwilkesboro", "NorthWilkesboro", "North Wilkesboro Speedway", "wilkesboro"),
            E("rockingham", "Rockingham", "Rockingham Speedway"),
            E("gateway", "Gateway", "World Wide Technology Raceway", "wwtr"),
            E("irwindale", "Irwindale", "Irwindale Speedway"),
            E("milwaukee", "Milwaukee", "Milwaukee Mile"),
            E("lanier", "Lanier", "Lanier National Speedway"),
            E("langley", "Langley", "Langley Speedway"),
            E("lakeland", "Lakeland", "Auburndale"),
            E("limaland", "LimaLand", "Limaland Motorsports Park"),
            E("knoxville", "Knoxville", "Knoxville Raceway"),
            E("volusia", "Volusia", "Volusia Speedway Park"),
            E("eldora", "Eldora", "Eldora Speedway"),
            E("williamsgrove", "WilliamsGrove", "Williams Grove Speedway"),
            E("oxford", "Oxford", "Oxford Plains Speedway"),
            E("southboston", "SouthBoston", "South Boston Speedway"),
            E("southernnational", "SouthernNational", "Southern National Motorsports Park"),
            E("stafford", "Stafford", "Stafford Motor Speedway"),
            E("thompson", "Thompson", "Thompson Speedway"),
            E("concordhalf", "Concord", "Concord Speedway", "concord"),
            E("wildwest", "WildWest", "Wild West Motorsports Park"),
            E("coronado", "Coronado", "NAS Coronado"),
            E("skidpad", "Skidpad"),
            E("centripetal", "Centripetal", "Centripetal Circuit")
        };

        // =====================================================================
        // Construcao dos mapas
        // =====================================================================
        private void ReconstruirMapas()
        {
            CarrosMap = MontarMapa(CarrosPadrao, CarrosUsuario, out var confCarros);
            PistasMap = MontarMapa(PistasPadrao, PistasUsuario, out var confPistas);
            CarrosConflitantes = confCarros;
            PistasConflitantes = confPistas;
            CatalogoAlterado?.Invoke();
        }

        private static Dictionary<string, string> MontarMapa(
            List<ContentEntry> padrao,
            Dictionary<string, string> usuario,
            out Dictionary<string, List<string>> conflitos)
        {
            var mapa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var conf = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            void Add(string alias, string oficial, bool doUsuario)
            {
                if (string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(oficial)) return;

                if (mapa.TryGetValue(alias, out var existente) &&
                    !existente.Equals(oficial, StringComparison.OrdinalIgnoreCase))
                {
                    if (doUsuario)
                    {
                        // Escolha explicita do usuario encerra o conflito
                        conf.Remove(alias);
                    }
                    else
                    {
                        if (!conf.TryGetValue(alias, out var lista))
                            conf[alias] = lista = new List<string> { existente };
                        if (!lista.Contains(oficial, StringComparer.OrdinalIgnoreCase)) lista.Add(oficial);
                    }
                }

                mapa[alias] = oficial;
            }

            foreach (var entrada in padrao)
            {
                Add(entrada.Oficial, entrada.Oficial, false);
                foreach (var alias in entrada.Aliases) Add(alias, entrada.Oficial, false);
            }

            // O que o usuario cadastrou tem prioridade e desfaz o conflito
            if (usuario != null)
                foreach (var kv in usuario) Add(kv.Key, kv.Value, true);

            conflitos = conf;
            return mapa;
        }

        public IEnumerable<string> CarrosOficiais => CarrosMap.Values.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(v => v);
        public IEnumerable<string> PistasOficiais => PistasMap.Values.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(v => v);

        // =====================================================================
        // Cadastro manual
        // =====================================================================
        public void AdicionarCarroManual(string sigla, string pastaOficial)
        {
            if (string.IsNullOrWhiteSpace(sigla) || string.IsNullOrWhiteSpace(pastaOficial)) return;

            CarrosUsuario[sigla] = pastaOficial.ToLowerInvariant();

            if (!NomeVariations.CarroVariations.ContainsKey(pastaOficial))
                NomeVariations.CarroVariations[pastaOficial] = new List<string> { sigla };
            else if (!NomeVariations.CarroVariations[pastaOficial].Contains(sigla, StringComparer.OrdinalIgnoreCase))
                NomeVariations.CarroVariations[pastaOficial].Add(sigla);

            ReconstruirMapas();
            SalvarCatalog();
        }

        public void AdicionarPistaManual(string sigla, string pastaOficial)
        {
            if (string.IsNullOrWhiteSpace(sigla) || string.IsNullOrWhiteSpace(pastaOficial)) return;

            PistasUsuario[sigla] = pastaOficial.ToLowerInvariant();

            if (!NomeVariations.PistaVariations.ContainsKey(pastaOficial))
                NomeVariations.PistaVariations[pastaOficial] = new List<string> { sigla };
            else if (!NomeVariations.PistaVariations[pastaOficial].Contains(sigla, StringComparer.OrdinalIgnoreCase))
                NomeVariations.PistaVariations[pastaOficial].Add(sigla);

            ReconstruirMapas();
            SalvarCatalog();
        }

        public void AdicionarVariacoesCarro(string pastaOficial, List<string> variacoes)
        {
            foreach (var variacao in variacoes ?? new List<string>())
                if (!string.IsNullOrWhiteSpace(variacao)) CarrosUsuario[variacao] = pastaOficial.ToLowerInvariant();

            ReconstruirMapas();
            SalvarCatalog();
        }

        public void AdicionarVariacoesPista(string pastaOficial, List<string> variacoes)
        {
            foreach (var variacao in variacoes ?? new List<string>())
                if (!string.IsNullOrWhiteSpace(variacao)) PistasUsuario[variacao] = pastaOficial.ToLowerInvariant();

            ReconstruirMapas();
            SalvarCatalog();
        }

        // =====================================================================
        // IMPORTAR DA INSTALACAO DO iRACING  (fonte da verdade)
        // Le as pastas reais de cars\ e tracks\ e registra cada uma como oficial.
        // =====================================================================
        public class ResultadoImportacao
        {
            public int CarrosNovos { get; set; }
            public int PistasNovas { get; set; }
            public List<string> CarrosAdicionados { get; set; } = new();
            public List<string> PistasAdicionadas { get; set; } = new();
            public string CaminhoUsado { get; set; } = "";
            public bool Sucesso { get; set; }
            public string Erro { get; set; } = "";
        }

        public static string LocalizarInstalacaoIRacing()
        {
            var candidatos = new List<string>
            {
                @"C:\Program Files (x86)\iRacing",
                @"C:\Program Files\iRacing",
                @"D:\iRacing",
                @"C:\iRacing"
            };

            foreach (var c in candidatos)
            {
                if (Directory.Exists(Path.Combine(c, "tracks")) || Directory.Exists(Path.Combine(c, "cars")))
                    return c;
            }

            return "";
        }

        public ResultadoImportacao ImportarDaInstalacao(string caminhoInstalacao = null)
        {
            var r = new ResultadoImportacao();

            if (string.IsNullOrWhiteSpace(caminhoInstalacao))
                caminhoInstalacao = LocalizarInstalacaoIRacing();

            if (string.IsNullOrWhiteSpace(caminhoInstalacao) || !Directory.Exists(caminhoInstalacao))
            {
                r.Erro = "Pasta de instalacao do iRacing nao encontrada. Escolha manualmente (ex.: C:\\Program Files (x86)\\iRacing).";
                return r;
            }

            r.CaminhoUsado = caminhoInstalacao;

            try
            {
                string pastaCarros = Path.Combine(caminhoInstalacao, "cars");
                string pastaPistas = Path.Combine(caminhoInstalacao, "tracks");

                if (Directory.Exists(pastaCarros))
                {
                    foreach (var oficial in ListarPastasConteudo(pastaCarros))
                    {
                        if (CarrosMap.ContainsKey(oficial)) continue;
                        CarrosUsuario[oficial] = oficial;
                        r.CarrosAdicionados.Add(oficial);
                    }
                }

                if (Directory.Exists(pastaPistas))
                {
                    foreach (var oficial in ListarPastasConteudo(pastaPistas))
                    {
                        if (PistasMap.ContainsKey(oficial)) continue;
                        PistasUsuario[oficial] = oficial;
                        r.PistasAdicionadas.Add(oficial);
                    }
                }

                r.CarrosNovos = r.CarrosAdicionados.Count;
                r.PistasNovas = r.PistasAdicionadas.Count;
                r.Sucesso = true;

                ReconstruirMapas();
                SalvarCatalog();
            }
            catch (Exception ex)
            {
                r.Erro = ex.Message;
            }

            return r;
        }

        /// <summary>
        /// Pastas de conteudo: "bmwm4gt3" e tambem os aninhados "radical\sr8".
        /// </summary>
        private static IEnumerable<string> ListarPastasConteudo(string raiz)
        {
            foreach (var dir in Directory.GetDirectories(raiz))
            {
                string nome = Path.GetFileName(dir).ToLowerInvariant();
                if (nome.StartsWith(".")) continue;

                var subs = Directory.GetDirectories(dir);
                // Pasta com conteudo proprio (tem arquivos) conta como oficial
                bool temArquivos = Directory.GetFiles(dir).Length > 0;

                if (temArquivos || subs.Length == 0)
                    yield return nome;

                foreach (var sub in subs)
                {
                    string nomeSub = Path.GetFileName(sub).ToLowerInvariant();
                    if (nomeSub.StartsWith(".")) continue;
                    if (Directory.GetFiles(sub).Length > 0)
                        yield return nome + "\\" + nomeSub;
                }
            }
        }

        /// <summary>
        /// Compara o catalogo com a instalacao e diz o que esta sobrando/faltando.
        /// Use para conferir se algum nome oficial do catalogo esta errado.
        /// </summary>
        public string ValidarContraInstalacao(string caminhoInstalacao = null)
        {
            if (string.IsNullOrWhiteSpace(caminhoInstalacao))
                caminhoInstalacao = LocalizarInstalacaoIRacing();

            if (string.IsNullOrWhiteSpace(caminhoInstalacao) || !Directory.Exists(caminhoInstalacao))
                return "Instalacao do iRacing nao encontrada.";

            var sb = new System.Text.StringBuilder();

            void Comparar(string subpasta, IEnumerable<string> oficiais, string titulo)
            {
                string raiz = Path.Combine(caminhoInstalacao, subpasta);
                if (!Directory.Exists(raiz)) return;

                var instalados = new HashSet<string>(ListarPastasConteudo(raiz), StringComparer.OrdinalIgnoreCase);
                var catalogo = new HashSet<string>(oficiais, StringComparer.OrdinalIgnoreCase);

                var soNoCatalogo = catalogo.Where(c => !instalados.Contains(c)).OrderBy(c => c).ToList();
                var soNaInstalacao = instalados.Where(i => !catalogo.Contains(i)).OrderBy(i => i).ToList();

                sb.AppendLine($"=== {titulo} ===");
                sb.AppendLine($"No catalogo mas NAO instalados ({soNoCatalogo.Count}) - possivel nome errado ou conteudo nao comprado:");
                foreach (var c in soNoCatalogo) sb.AppendLine("   - " + c);
                sb.AppendLine($"Instalados mas FORA do catalogo ({soNaInstalacao.Count}) - use Importar da Instalacao:");
                foreach (var i in soNaInstalacao) sb.AppendLine("   + " + i);
                sb.AppendLine();
            }

            Comparar("cars", CarrosOficiais, "CARROS");
            Comparar("tracks", PistasOficiais, "PISTAS");

            return sb.ToString();
        }

        // =====================================================================
        // Persistencia
        // =====================================================================
        public void CarregarCatalog()
        {
            CarrosUsuario = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            PistasUsuario = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                if (File.Exists(_catalogPath))
                {
                    string json = File.ReadAllText(_catalogPath);
                    var salvo = JsonSerializer.Deserialize<CatalogSalvo>(json);

                    if (salvo != null && salvo.Versao >= CatalogoVersao)
                    {
                        CarrosUsuario = new Dictionary<string, string>(salvo.CarrosUsuario ?? new(), StringComparer.OrdinalIgnoreCase);
                        PistasUsuario = new Dictionary<string, string>(salvo.PistasUsuario ?? new(), StringComparer.OrdinalIgnoreCase);
                    }
                    else
                    {
                        // Catalogo antigo (formato v1/v2). Guarda copia e DESCARTA,
                        // porque e ele que contem as detecoes ruins tipo bmw/circuit.
                        try
                        {
                            string backup = _catalogPath + ".v" + (salvo?.Versao ?? 1) + ".bak";
                            File.Copy(_catalogPath, backup, true);
                        }
                        catch { }
                    }
                }
            }
            catch
            {
                // json corrompido: segue com catalogo do codigo
            }

            ReconstruirMapas();
        }

        public void SalvarCatalog()
        {
            try
            {
                var salvo = new CatalogSalvo
                {
                    Versao = CatalogoVersao,
                    CarrosUsuario = CarrosUsuario,
                    PistasUsuario = PistasUsuario
                };

                string json = JsonSerializer.Serialize(salvo, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_catalogPath, json);
            }
            catch (Exception ex)
            {
                throw new Exception($"Erro ao salvar catalogo: {ex.Message}");
            }
        }
    }

    public class CatalogSalvo
    {
        public int Versao { get; set; } = 1;
        public Dictionary<string, string> CarrosUsuario { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> PistasUsuario { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // Formato antigo (ignorado na leitura, mantido para nao quebrar desserializacao)
        public Dictionary<string, string> Carros { get; set; }
        public Dictionary<string, string> Pistas { get; set; }
    }
}
