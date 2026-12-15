#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace SinisterSetupManager
{
    public class NomeVariations
    {
        // Variações comuns de nomes de carros
        public static Dictionary<string, List<string>> CarroVariations = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            // BMW
            { "bmwm4gt3", new List<string> { "m4", "m4gt3", "bmwm4", "bmmm4", "bmw m4", "bmw-m4", "m4-gt3", "bmw-m4-gt3" } },
            { "ferrari296gt3", new List<string> { "296", "f296", "ferrari296", "fer296", "296gt3", "ferrari-296", "296-gt3" } },
            { "porsche992rgt3", new List<string> { "992", "p992", "por992", "porsche992", "992r", "992-gt3", "porsche-992", "911", "911gt3" } },
            { "lamborghinievogt3", new List<string> { "lambo", "lgt3", "huracan", "huracán", "lamborghini", "lambo-gt3", "huracan-gt3", "lamborghini-gt3" } },
            { "mercedesamgevogt3", new List<string> { "merc", "mercedes", "amg", "mercgt3", "mercedes-gt3", "amg-gt3", "merc-amg" } },
            { "chevyvettez06rgt3", new List<string> { "vette", "corvette", "z06", "c8", "c8r", "vette-gt3", "corvette-gt3", "z06-gt3", "chevy-c8" } },
            { "fordmustanggt3", new List<string> { "mustang", "ford", "fordgt3", "mustang-gt3", "ford-mustang", "stang" } },
            { "mclaren720sgt3", new List<string> { "mclaren", "720s", "mclaren720", "720s-gt3", "mclaren-720s" } },
            { "amvantageevogt3", new List<string> { "aston", "vantage", "amr", "aston-martin", "amr-gt3", "vantage-gt3" } },
            { "acuransxevo22gt3", new List<string> { "nsx", "acura", "nsx-gt3", "acura-nsx", "honda-nsx" } },
            { "cadillacvseriesgtp", new List<string> { "cadillac", "caddy", "v-series", "vseries", "cad-gtp", "v-series-r" } },
            { "porsche963gtp", new List<string> { "963", "porsche963", "963-gtp", "porsche-963" } },
            { "bmwlmdh", new List<string> { "bmw", "hybrid", "lmdh", "bmw-hybrid", "m-hybrid" } },
            { "ferrari499p", new List<string> { "499", "ferrari499", "499p", "ferrari-499" } },
            { "acuraarx06gtp", new List<string> { "arx06", "acura", "arx-06", "acura-gtp" } },
            { "nissangtpzxt", new List<string> { "nissan", "zxt", "nissan-gtp", "zxt-gtp" } },

            // GT4
            { "bmwm4gt4", new List<string> { "m4gt4", "bmwm4", "m4-gt4", "bmw-m4-gt4" } },
            { "porsche718gt4", new List<string> { "718", "porsche718", "718-gt4", "cayman", "cayman-gt4" } },
            { "mercedesamggt4", new List<string> { "mercgt4", "mercedes-gt4", "amg-gt4" } },
            { "fordmustanggt4", new List<string> { "mustanggt4", "mustang-gt4", "ford-gt4" } },
            { "amvantagegt4", new List<string> { "astongt4", "vantage-gt4", "amr-gt4" } },
            { "mclaren570sgt4", new List<string> { "570s", "mclaren570", "570s-gt4", "mclaren-570s" } },

            // GTE
            { "bmwm8gte", new List<string> { "m8", "bmwm8", "m8-gte", "bmw-m8-gte" } },
            { "fordgt2017", new List<string> { "fordgt", "ford-gte", "ford-2017" } },
            { "porsche991rsr", new List<string> { "rsr", "porsche-rsr", "911-rsr", "991-rsr" } },
            { "c8rvettegte", new List<string> { "c8gte", "corvette-gte", "c8-r", "vette-gte" } },

            // Protótipos
            { "porsche9922cup", new List<string> { "cup", "992cup", "porsche-cup", "911-cup" } },
            { "dallaraf3", new List<string> { "f3", "dallara-f3", "formula3" } },
            { "dallarair18", new List<string> { "ir18", "indycar", "dallara-ir18" } },
            { "ligierjsp320", new List<string> { "lmp3", "ligier", "jsp320", "ligier-lmp3" } },
            { "porsche919", new List<string> { "919", "porsche-919", "lmp1" } },

            // Fórmulas
            { "formulair04", new List<string> { "f4", "formula4", "fia-f4" } },
            { "formularenault20", new List<string> { "fr2.0", "renault2.0", "formula-renault" } },
            { "formulavee", new List<string> { "vee", "formula-vee", "fv" } },
            { "superformulasf23", new List<string> { "sf23", "superformula", "sf", "super-f" } },

            // Stock Cars
            { "mx5\\mx52016", new List<string> { "mx5", "miata", "mazda", "mx-5", "mx5-cup" } },
            { "toyotagr86", new List<string> { "gr86", "toyota86", "86", "gr-86" } },
            { "hondacivictyper", new List<string> { "civic", "honda", "civic-type-r", "ctr" } },
            { "hyundaielantracn7", new List<string> { "elantra", "hyundai", "elantra-n", "tcr" } },
            { "hyundaivelostern", new List<string> { "veloster", "hyundai", "veloster-n" } },
        };

        // Variações comuns de nomes de pistas
        public static Dictionary<string, List<string>> PistaVariations = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "fuji", new List<string> { "fujispeedway", "fuji-international", "fujispd" } },
            { "lemans", new List<string> { "le mans", "24h", "24heures", "circuit24h", "mans" } },
            { "miami", new List<string> { "miami-international", "mia", "miamiautodrome" } },
            { "spa", new List<string> { "spa-francorchamps", "francorchamps", "spa24h", "spa-24h" } },
            { "monza", new List<string> { "monza-eni", "autodromomonza", "monzagp" } },
            { "daytona\\2011", new List<string> { "daytona", "daytona-international", "daytona-speedway", "dis" } },
            { "sebring", new List<string> { "sebring-international", "sebring-raceway", "12h", "12hours" } },
            { "watkinsglen\\2021", new List<string> { "watkins", "wglen", "watkins-glen", "the-glen" } },
            { "suzuka", new List<string> { "suzuka-circuit", "suzuka-ring", "suzuka-f1" } },
            { "interlagos", new List<string> { "interlagos", "saopaulo", "autodromo-jose-carlos-pace", "brasilia" } },
            { "nurburgring\\combined", new List<string> { "nordschleife", "nurburgring", "nords", "green-hell", "ring", "n24" } },
            { "nurburgring", new List<string> { "nurburgring-gp", "gp-strecke", "nuerburgring" } },
            { "silverstone\\2019", new List<string> { "silverstone", "silverstone-gp", "silverstone-international" } },
            { "bathurst", new List<string> { "mount-panorama", "bathurst-1000", "the-mountain", "panorama" } },
            { "cota", new List<string> { "circuitoftheamericas", "cotaa", "austin", "texas", "cota-gp" } },
            { "roadamerica", new List<string> { "road-america", "elkhart-lake", "ra" } },
            { "hockenheim", new List<string> { "hockenheimring", "hockenheim-gp", "baden-wurttemberg" } },
            { "adelaide", new List<string> { "adelaide-street", "adelaide-circuit", "australia-street" } },
            { "virginia\\2022", new List<string> { "vir", "virginia-international", "virginia-raceway" } },
            { "barcelona", new List<string> { "catalunya", "barcelona-catalunya", "montmelo", "spanish-gp" } },
            { "zandvoort\\2023", new List<string> { "zandvoort", "dutch-gp", "netherlands", "circuit-park-zandvoort" } },
            { "spielberg", new List<string> { "redbullring", "rbr", "red-bull-ring", "austrian-gp", " Spielberg" } },
            { "mugello\\short", new List<string> { "mugello", "mugello-circuit", "italian-gp" } },
            { "brandshatch", new List<string> { "brands-hatch", "brands", "indianapolis", "brands-gp" } },
            { "lagunaseca", new List<string> { "laguna", "laguna-seca", "mazda-raceway", "secac" } },
            { "imola", new List<string> { "enzo-dino", "autodromo-enzo", "san-marino", "emilia-romagna" } },
            { "longbeach", new List<string> { "long-beach", "lb", "grand-prix", "street-course" } },
            { "roadatlanta", new List<string> { "road-atlanta", "atlanta", "petit-le-mans" } },
            { "algarve", new List<string> { "portimao", "algarve-international", "portuguese-circuit" } },
            { "twinring", new List<string> { "motegi", "mobility-resort", "japanese-circuit" } },
            { "oran", new List<string> { "oran-park", "oran-park-raceway", "australian-circuit" } },
            { "okayama", new List<string> { "okayama-international", "japanese-circuit" } },
            { "donington", new List<string> { "donington-park", "donington-gp", "british-circuit" } },
            { "montreal", new List<string> { "gilles-villeneuve", "circuit-gilles", "canadian-gp", "montreal-circuit" } },
            { "oschersleben", new List<string> { "motorsport-arena", "german-circuit" } },
            { "ledenon", new List<string> { "circuit-ledenon", "french-circuit" } },
            { "stpetersburg", new List<string> { "st-pete", "st-petersburg", "florida-street" } },
            { "portland", new List<string> { "portland-international", "oregon-circuit" } },
            { "magnycours", new List<string> { "nevers-magny-cours", "magny-cours", "french-gp" } },
            { "jerez", new List<string> { "jerez-angel-nieto", "spanish-circuit", "jerez-circuit" } },
            { "paulricard", new List<string> { "circuit-paul-ricard", "french-circuit", "le-castellet" } },
            { "estoril", new List<string> { "autodromo-do-estoril", "portuguese-circuit" } },
            { "kyalami", new List<string> { "kyalami-grand-prix", "south-african-circuit" } },
            { "istanbul", new List<string> { "istanbul-park", "turkish-circuit", "turkish-gp" } },
            { "shanghai", new List<string> { "shanghai-international", "chinese-gp", "chinese-circuit" } },
            { "midohio", new List<string> { "mid-ohio", "lexington", "american-circuit" } },
            { "mosport", new List<string> { "canadian-tire", "ctmp", "canadian-circuit" } },
            { "limerock\\2019", new List<string> { "lime-rock", "limerock-park", "american-circuit" } },
            { "oulton", new List<string> { "oulton-park", "british-circuit" } },
            { "knockhill", new List<string> { "knockhill-racing", "scottish-circuit" } },
            { "cadwell", new List<string> { "cadwell-park", "british-circuit" } },
            { "charlotte\\2018", new List<string> { "charlotte", "cms", "roval", "charlotte-motor" } },
            { "indianapolis\\2022", new List<string> { "indy", "indianapolis", "brickyard", "ims" } },
            { "lasvegas", new List<string> { "vegas", "lvms", "las-vegas-motor" } },
            { "california", new List<string> { "autoclub", "fontana", "acs" } },
            { "michigan2018", new List<string> { "michigan", "mis", "brooklyn" } },
            { "pocono", new List<string> { "pocono-raceway", "tricky-triangle" } },
            { "texas", new List<string> { "tms", "fort-worth", "texas-motor" } },
            { "talladega", new List<string> { "talladega", "dega", "ala" } },
            { "bristol", new List<string> { "bristol", "tennessee", "thunder-valley" } },
            { "martinsville", new List<string> { "martinsville", "paperclip", "virginia" } },
            { "richmond", new List<string> { "richmond", "rir", "virginia" } },
            { "dover", new List<string> { "dover", "monster-mile", "delaware" } },
            { "kansas", new List<string> { "kansas", "k Speedway" } },
            { "kentucky\\2020", new List<string> { "kentucky", "sparta", "kys" } },
            { "newhampshire", new List<string> { "new-hampshire", "loudon", "magic-mile" } },
            { "iowa", new List<string> { "iowa", "newton", "cornfields" } },
            { "chicago", new List<string> { "chicago", "street-course", "illinois" } },
            { "nashville", new List<string> { "nashville", "tennessee", "fairgrounds" } },
            { "homestead", new List<string> { "homestead", "miami", "florida" } },
            { "darlington", new List<string> { "darlington", "track-too-tough", "south-carolina" } },
            { "northwilkesboro", new List<string> { "north-wilkesboro", "carolina", "nw" } }
        };

        // Obtém todas as variações para um carro específico
        public static List<string> GetCarroVariations(string carroOficial)
        {
            var variations = new List<string> { carroOficial };

            if (CarroVariations.ContainsKey(carroOficial))
            {
                variations.AddRange(CarroVariations[carroOficial]);
            }

            // Adiciona variações baseadas no nome oficial
            string normalized = FuzzyMatcher.NormalizeText(carroOficial);
            variations.Add(normalized);

            // Remove sublinhados e barras
            variations.Add(carroOficial.Replace("\\", "").Replace("_", ""));
            variations.Add(carroOficial.Replace("\\", "-").Replace("_", "-"));

            return variations.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Obtém todas as variações para uma pista específica
        public static List<string> GetPistaVariations(string pistaOficial)
        {
            var variations = new List<string> { pistaOficial };

            if (PistaVariations.ContainsKey(pistaOficial))
            {
                variations.AddRange(PistaVariations[pistaOficial]);
            }

            // Adiciona variações baseadas no nome oficial
            string normalized = FuzzyMatcher.NormalizeText(pistaOficial);
            variations.Add(normalized);

            // Remove sublinhados e barras
            variations.Add(pistaOficial.Replace("\\", "").Replace("_", ""));
            variations.Add(pistaOficial.Replace("\\", "-").Replace("_", "-"));

            return variations.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Encontra carro correspondente usando variações e fuzzy matching
        public static string FindCarroMatch(string searchTerm, Dictionary<string, string> carrosMap, double threshold = 0.6)
        {
            if (string.IsNullOrEmpty(searchTerm)) return null;

            string normalizedSearch = FuzzyMatcher.NormalizeText(searchTerm);

            // Primeiro tenta correspondência exata
            foreach (var kvp in carrosMap)
            {
                if (FuzzyMatcher.NormalizeText(kvp.Key) == normalizedSearch ||
                    FuzzyMatcher.NormalizeText(kvp.Value) == normalizedSearch)
                {
                    return kvp.Value;
                }
            }

            // Tenta correspondência com variações
            foreach (var kvp in carrosMap)
            {
                var variations = GetCarroVariations(kvp.Value);
                foreach (var variation in variations)
                {
                    if (FuzzyMatcher.NormalizeText(variation) == normalizedSearch)
                        return kvp.Value;
                }
            }

            // Tenta fuzzy matching com todos os candidatos
            var allCandidates = carrosMap.Values.Concat(carrosMap.Keys).ToList();
            return FuzzyMatcher.FindBestMatch(searchTerm, allCandidates, threshold);
        }

        // Encontra pista correspondente usando variações e fuzzy matching
        public static string FindPistaMatch(string searchTerm, Dictionary<string, string> pistasMap, double threshold = 0.6)
        {
            if (string.IsNullOrEmpty(searchTerm)) return null;

            string normalizedSearch = FuzzyMatcher.NormalizeText(searchTerm);

            // Primeiro tenta correspondência exata
            foreach (var kvp in pistasMap)
            {
                if (FuzzyMatcher.NormalizeText(kvp.Key) == normalizedSearch ||
                    FuzzyMatcher.NormalizeText(kvp.Value) == normalizedSearch)
                {
                    return kvp.Value;
                }
            }

            // Tenta correspondência com variações
            foreach (var kvp in pistasMap)
            {
                var variations = GetPistaVariations(kvp.Value);
                foreach (var variation in variations)
                {
                    if (FuzzyMatcher.NormalizeText(variation) == normalizedSearch)
                        return kvp.Value;
                }
            }

            // Tenta fuzzy matching com todos os candidatos
            var allCandidates = pistasMap.Values.Concat(pistasMap.Keys).ToList();
            return FuzzyMatcher.FindBestMatch(searchTerm, allCandidates, threshold);
        }
    }
}