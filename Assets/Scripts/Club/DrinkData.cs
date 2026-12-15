using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TacoTorto.Club
{
    public enum GlassType { Rocks, Highball, Balloon, Copper, Margarita, Cocktail, Wine, Hurricane, Coupe }
    public enum Garnish { None, LimeWedge, LimeWheel, Mint, Salt, OrangeSlice, Cherry, Olive, LemonTwist, Pineapple, CoffeeBeans }
    public enum Method { MuddleBuild, Build, Shake, Stir, Blend, Pour }

    public class Ingredient
    {
        public string name; public float ml, abv; public Color color; public string bottle;
        /// <summary>bottle = rótulo curto da garrafa que o barman pega (vazio = sólido, sem garrafa).</summary>
        public Ingredient(string n, float ml, float abv, string hex, string bottle) { name = n; this.ml = ml; this.abv = abv; ColorUtility.TryParseHtmlString(hex, out color); this.bottle = bottle; }
    }

    public class Drink
    {
        public string id, name, description, flavor, origin, era, source;
        public string[] story;          // o que o barman conta, em falas
        public GlassType glass; public Method method; public Garnish garnish;
        public bool ice = true;
        /// <summary>Água do gelo derretido (ml) somada ao volume, conforme o preparo.</summary>
        public float dilution;
        public Color liquid;
        public Ingredient[] parts;

        /// <summary>Teor aproximado calculado das próprias proporções usadas no jogo (álcool puro / volume final).</summary>
        public float Abv
        {
            get
            {
                float alc = 0f, vol = dilution;
                foreach (var p in parts) { alc += p.ml * p.abv / 100f; vol += p.ml; }
                return vol > 0f ? alc / vol * 100f : 0f;
            }
        }
        public int AbvRounded { get { return Mathf.RoundToInt(Abv); } }

        public string IngredientText
        {
            get
            {
                var l = new List<string>();
                foreach (var p in parts) l.Add(p.ml > 0f && p.bottle.Length > 0 ? Mathf.RoundToInt(p.ml).ToString(CultureInfo.InvariantCulture) + " ml de " + p.name : p.name);
                return string.Join("  •  ", l.ToArray());
            }
        }

        public string EffectText
        {
            get
            {
                float i = DrunkSystem.IntensityFor(Abv);
                return "Deixa o personagem bêbado por 120 s: mira com balanço " + DrunkSystem.LevelName(i).ToLowerInvariant() + ".";
            }
        }
    }

    /// <summary>
    /// Os 16 drinques do cardápio. Proporções baseadas nas receitas oficiais da IBA (iba-world.com);
    /// histórias resumidas da Wikipédia em inglês, mantendo as incertezas das fontes. Referências em Assets/Premium/REFERENCIAS_DRINKS.md.
    /// </summary>
    public static class DrinkData
    {
        static Ingredient I(string n, float ml, float abv, string hex, string bottle = "") { return new Ingredient(n, ml, abv, hex, bottle); }
        static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        public const int PerPage = 8;
        static Drink[] all;
        public static Drink[] All { get { if (all == null) all = Build(); return all; } }

        static Drink[] Build()
        {
            return new[]
            {
                // ------------------------------------------------------------- página 1
                new Drink { id = "caipirinha", name = "Caipirinha", glass = GlassType.Rocks, method = Method.MuddleBuild, garnish = Garnish.LimeWedge, liquid = C("#CFE08A"), dilution = 75f,
                    parts = new[] { I("cachaça", 60, 40, "#F4F1DA", "CACHAÇA"), I("sumo do limão", 25, 0, "#C5D86A"), I("4 colheres de açúcar", 12, 0, "#F6F2E8") },
                    description = "Limão, açúcar e cachaça macerados no próprio copo. O coquetel nacional do Brasil.",
                    flavor = "Cítrico, doce e com o fundo vegetal da cana.", origin = "Interior de São Paulo, Brasil", era = "Século XIX / c. 1918",
                    source = "Wikipedia, \"Caipirinha\" (rev. 1389033627); IBA",
                    story = new[] {
                        "A caipirinha é paulista, mas a origem exata ninguém sabe provar.",
                        "Há historiadores que a situam no século XIX, entre fazendeiros de Piracicaba, como bebida de festa numa região de canavial.",
                        "Outros falam de 1918 e de um remédio caseiro contra a gripe espanhola, com limão, alho e mel.",
                        "Com o tempo saíram o alho e o mel, entraram o açúcar e o gelo. O nome é o diminutivo de caipira.",
                        "Em 2003 ela foi reconhecida como patrimônio cultural brasileiro. Com vodca vira caipiroska; com rum, caipiríssima." } },

                new Drink { id = "mojito", name = "Mojito", glass = GlassType.Highball, method = Method.MuddleBuild, garnish = Garnish.Mint, liquid = C("#DCEBA8"), dilution = 30f,
                    parts = new[] { I("rum branco cubano", 45, 40, "#F7F5E8", "RUM"), I("sumo de limão", 20, 0, "#CBDA78", "LIMÃO"), I("6 ramos de hortelã", 0, 0, "#3F8A3A"), I("2 colheres de açúcar", 8, 0, "#F6F2E8"), I("água com gás", 45, 0, "#E8F2F2", "SODA") },
                    description = "Hortelã levemente amassada, rum, limão e soda sobre muito gelo.",
                    flavor = "Refrescante, herbal, agridoce e borbulhante.", origin = "Havana, Cuba", era = "Raízes antigas; consagrado no século XX",
                    source = "Wikipedia, \"Mojito\" (rev. 1390469404); IBA",
                    story = new[] {
                        "O mojito nasceu em Havana, mas a história exata é discutida.",
                        "Uma versão volta à aguardente de cana que marinheiros misturavam com limão e hortelã como remédio.",
                        "Há quem ligue a mistura a Sir Francis Drake e a um antepassado chamado El Draque.",
                        "O nome talvez venha do mojo, um tempero cubano de limão, ou de mojadito, levemente molhado.",
                        "Dizem que Hemingway era fã e que a Bodeguita del Medio ficou famosa por isso, mas biógrafos duvidam." } },

                new Drink { id = "margarita", name = "Margarita", glass = GlassType.Margarita, method = Method.Shake, garnish = Garnish.Salt, ice = false, liquid = C("#E4E89A"), dilution = 25f,
                    parts = new[] { I("tequila 100% agave", 50, 40, "#F5F0D0", "TEQUILA"), I("licor triple sec", 20, 40, "#F8EFD2", "TRIPLE SEC"), I("sumo de limão", 15, 0, "#CBDA78", "LIMÃO") },
                    description = "Tequila, licor de laranja e limão, batidos e servidos com borda de sal.",
                    flavor = "Cítrico, seco, com sal na borda realçando o agave.", origin = "México", era = "Anos 1930-1940",
                    source = "Wikipedia, \"Margarita\" (rev. 1387947191); IBA",
                    story = new[] {
                        "Quem inventou a margarita? Pergunte a cinco cidades e ouvirá cinco histórias.",
                        "O historiador David Wondrich a vê como um Daisy, um coquetel antigo, feito com tequila. Margarita quer dizer margarida.",
                        "Há relatos de Tijuana e Ensenada entre os anos 1930 e 1940, e de um bar em Ciudad Juárez, em 1942.",
                        "A primeira receita publicada com esse nome que se conhece saiu na revista Esquire, em dezembro de 1953.",
                        "Depois vieram as versões congeladas e de fruta. A da IBA é esta: tequila, triple sec e limão fresco." } },

                new Drink { id = "gintonica", name = "Gin Tônica", glass = GlassType.Balloon, method = Method.Build, garnish = Garnish.LimeWheel, liquid = C("#E6F0F0"), dilution = 20f,
                    parts = new[] { I("gim", 50, 40, "#F2F8F8", "GIN"), I("água tônica", 100, 0, "#E8F2F2", "TÔNICA") },
                    description = "Gim e tônica sobre gelo, com uma roda de limão. A tônica vem pela colher para não perder o gás.",
                    flavor = "Seco, amargo do quinino e perfumado de zimbro.", origin = "Índia britânica", era = "Século XIX",
                    source = "Wikipedia, \"Gin and tonic\" (rev. 1388632275)",
                    story = new[] {
                        "Na Índia do século XIX, a malária assombrava os britânicos, e o quinino era o remédio conhecido.",
                        "A água tônica, com quinino, era amarga demais. Os oficiais juntaram açúcar e a ração de gim para engolir a dose.",
                        "A primeira menção impressa conhecida é um grito pedindo a bebida numa corrida de cavalos.",
                        "Hoje a tônica tem muito menos quinino e não serve como remédio. O drinque ficou pelo prazer.",
                        "Taça balão, muito gelo e guarnições botânicas são a moda recente." } },

                new Drink { id = "moscowmule", name = "Moscow Mule", glass = GlassType.Copper, method = Method.Build, garnish = Garnish.LimeWheel, liquid = C("#E3CF8E"), dilution = 25f,
                    parts = new[] { I("vodca", 45, 40, "#F4F8F8", "VODCA"), I("ginger beer", 120, 0, "#DEC27C", "GINGER"), I("sumo de limão", 10, 0, "#CBDA78", "LIMÃO") },
                    description = "Vodca, cerveja de gengibre e limão na caneca de cobre.",
                    flavor = "Picante do gengibre, cítrico e muito gelado.", origin = "Estados Unidos (apesar do nome)", era = "c. 1941",
                    source = "Wikipedia, \"Moscow mule\" (rev. 1377908917); IBA",
                    story = new[] {
                        "De Moscou só o nome: a mula nasceu nos Estados Unidos, no começo dos anos 1940.",
                        "A versão clássica junta John Martin, que vendia vodca Smirnoff, e Jack Morgan, que fabricava ginger beer, num bar de Nova York.",
                        "Outra diz que o barman Wes Price só queria limpar o porão cheio de estoque parado.",
                        "Martin rodava os bares com uma câmera Polaroid, fotografando barmen com a caneca de cobre.",
                        "Foi assim que ajudou a popularizar a vodca entre os americanos. A caneca virou a marca do drinque." } },

                new Drink { id = "cubalibre", name = "Cuba Libre", glass = GlassType.Highball, method = Method.Build, garnish = Garnish.LimeWedge, liquid = C("#4A2416"), dilution = 20f,
                    parts = new[] { I("rum branco", 50, 40, "#F7F5E8", "RUM"), I("refrigerante de cola", 120, 0, "#3A1A10", "COLA"), I("sumo de limão", 10, 0, "#CBDA78", "LIMÃO") },
                    description = "Rum, cola e limão montados direto no copo longo.",
                    flavor = "Doce, caramelado, com a ponta ácida do limão.", origin = "Cuba", era = "Início do século XX",
                    source = "Wikipedia, \"Rum and Coke\" (rev. 1388641992); IBA",
                    story = new[] {
                        "Cuba libre, Cuba livre, era o lema do movimento de independência cubano.",
                        "O drinque surgiu pouco depois de 1900, quando a Coca-Cola engarrafada começou a chegar à ilha.",
                        "Um executivo da Bacardi jurou em cartório ter visto o primeiro, em Havana, em agosto de 1900. Há quem desconfie do testemunho interessado.",
                        "Na Lei Seca americana a cola disfarçava rum ruim; na Segunda Guerra, o drinque se espalhou de vez.",
                        "Em 1943 o calipso \"Rum and Coca-Cola\", de Trinidad, deixou a dupla ainda mais famosa." } },

                new Drink { id = "aperolspritz", name = "Aperol Spritz", glass = GlassType.Wine, method = Method.Build, garnish = Garnish.OrangeSlice, liquid = C("#EE7A2B"), dilution = 20f,
                    parts = new[] { I("prosecco", 90, 11, "#F3E7B0", "PROSECCO"), I("Aperol", 60, 11, "#E8561E", "APEROL"), I("um toque de soda", 15, 0, "#E8F2F2", "SODA") },
                    description = "Prosecco, Aperol e um toque de soda, com fatia de laranja.",
                    flavor = "Leve, amargo-doce, alaranjado e borbulhante.", origin = "Vêneto, Itália", era = "Século XIX; Aperol de 1919",
                    source = "Wikipedia, \"Spritz (cocktail)\" (rev. 1381160275); IBA",
                    story = new[] {
                        "No Vêneto sob os Habsburgo, soldados austríacos achavam o vinho local forte demais.",
                        "Pediam um borrifo de água, spritzen em alemão. Era vinho com água, só isso.",
                        "O Aperol nasceu em Pádua, em 1919, e entre os anos 1920 e 1930 os aperitivos amargos entraram na mistura.",
                        "A receita moderna, com prosecco, se firmou nos anos 1970.",
                        "Na década de 2010 o spritz conquistou o mundo como aperitivo de fim de tarde." } },

                new Drink { id = "pinacolada", name = "Piña Colada", glass = GlassType.Hurricane, method = Method.Blend, garnish = Garnish.Pineapple, liquid = C("#F5E6AE"), dilution = 30f,
                    parts = new[] { I("rum branco", 50, 40, "#F7F5E8", "RUM"), I("creme de coco", 30, 0, "#F8F5EC", "COCO"), I("suco de abacaxi", 50, 0, "#F0CF4A", "ABACAXI") },
                    description = "Rum, coco e abacaxi batidos com gelo até ficar cremoso.",
                    flavor = "Cremoso, tropical e doce.", origin = "Porto Rico", era = "Anos 1950",
                    source = "Wikipedia, \"Piña colada\" (rev. 1389430545); IBA",
                    story = new[] {
                        "O nome quer dizer abacaxi coado.",
                        "Uma lenda atribui uma mistura parecida ao pirata porto-riquenho Cofresí, no século XIX.",
                        "O que se sabe é que em 1954 o professor Ramón López Irizarry criou um creme de coco que mudou tudo.",
                        "No hotel Caribe Hilton, em San Juan, o barman Ramón Marrero é apontado como o criador naquele ano; outros disputam o título.",
                        "Desde 1978 ela é a bebida oficial de Porto Rico." } },

                // ------------------------------------------------------------- página 2
                new Drink { id = "negroni", name = "Negroni", glass = GlassType.Rocks, method = Method.Stir, garnish = Garnish.OrangeSlice, liquid = C("#B5231C"), dilution = 20f,
                    parts = new[] { I("gim", 30, 40, "#F2F8F8", "GIN"), I("Campari", 30, 25, "#C9141A", "CAMPARI"), I("vermute tinto doce", 30, 16, "#6E1E18", "VERMUTE ROSSO") },
                    description = "Partes iguais de gim, Campari e vermute, mexidas sobre gelo.",
                    flavor = "Amargo, herbal e encorpado.", origin = "Itália (receita documentada também na França)", era = "Anos 1920-1950",
                    source = "Wikipedia, \"Negroni\" (rev. 1384393633); IBA",
                    story = new[] {
                        "A história mais contada: Florença, 1919. O conde Camillo Negroni pede ao barman Fosco Scarselli um Americano mais forte.",
                        "Sai a soda, entra o gim. É bonita, mas faltam documentos da época, e o drinque dele era diferente do de hoje.",
                        "A combinação em partes iguais aparece em livros franceses do fim dos anos 1920.",
                        "O nome Negroni só se impõe no fim dos anos 1940, e nos anos 1950 a bebida vira moda.",
                        "Orson Welles escreveu de Roma, em 1947, que o amargo fazia bem ao fígado e o gim fazia mal, e que se compensavam." } },

                new Drink { id = "oldfashioned", name = "Old Fashioned", glass = GlassType.Rocks, method = Method.Stir, garnish = Garnish.OrangeSlice, liquid = C("#B4651C"), dilution = 12f,
                    parts = new[] { I("bourbon", 45, 45, "#B46A20", "BOURBON"), I("2 gotas de Angostura", 1, 44, "#5A1E12", "ANGOSTURA"), I("1 cubo de açúcar", 4, 0, "#F6F2E8"), I("um pouco de água", 4, 0, "#E8F2F2", "ÁGUA") },
                    description = "Açúcar, bitters e uísque mexidos devagar no copo baixo.",
                    flavor = "Forte, adocicado, com baunilha e especiarias.", origin = "Estados Unidos", era = "Início do século XIX; nome dos anos 1880",
                    source = "Wikipedia, \"Old fashioned (cocktail)\" (rev. 1388599772); IBA",
                    story = new[] {
                        "Em 1806, um jornal de Nova York definiu coquetel: destilado, bitters, água e açúcar.",
                        "Décadas depois os bares enfeitavam tudo com licores, e os fregueses pediam o drinque à moda antiga. Daí o nome.",
                        "Há quem diga que foi criado no Pendennis Club, em Louisville. Mito: o nome já saía em jornal antes de o clube existir.",
                        "A primeira receita conhecida com esse nome é de Chicago, em 1888.",
                        "Louisville o adotou como coquetel oficial em 2015." } },

                new Drink { id = "drymartini", name = "Dry Martini", glass = GlassType.Cocktail, method = Method.Stir, garnish = Garnish.Olive, ice = false, liquid = C("#EEF2E2"), dilution = 15f,
                    parts = new[] { I("gim", 60, 40, "#F2F8F8", "GIN"), I("vermute seco", 10, 18, "#EFEBC8", "VERMUTE SECO") },
                    description = "Gim e um nada de vermute, mexidos com gelo e coados numa taça gelada.",
                    flavor = "Muito seco, limpo e forte.", origin = "Estados Unidos", era = "Fim do século XIX / começo do XX",
                    source = "Wikipedia, \"Martini (cocktail)\" (rev. 1391539340); IBA",
                    story = new[] {
                        "A origem do martini é nebulosa.",
                        "Pode vir do vermute Martini, ou de um coquetel Martinez servido na Califórnia na década de 1860.",
                        "Em 1907, um guia de San Francisco já trazia um Dry Martini parecido com o nosso, com azeitona.",
                        "Ao longo do século XX o vermute foi sumindo: de meio a meio para quase nada.",
                        "Noël Coward teria dito que o martini perfeito é encher a taça de gim e acenar na direção da Itália." } },

                new Drink { id = "whiskeysour", name = "Whiskey Sour", glass = GlassType.Rocks, method = Method.Shake, garnish = Garnish.Cherry, liquid = C("#D9A441"), dilution = 30f,
                    parts = new[] { I("bourbon", 45, 45, "#B46A20", "BOURBON"), I("sumo de limão siciliano", 25, 0, "#E8D86A", "LIMÃO SIC."), I("xarope de açúcar", 20, 0, "#F2E6C0", "XAROPE") },
                    description = "Bourbon, limão e açúcar batidos com força.",
                    flavor = "Azedo, doce e amadeirado.", origin = "Estados Unidos (há versão sobre o Peru/Chile)", era = "c. 1870",
                    source = "Wikipedia, \"Whiskey sour\" (rev. 1384010969); IBA",
                    story = new[] {
                        "O sour é uma fórmula antiga: destilado, cítrico e açúcar.",
                        "A menção mais antiga conhecida ao whiskey sour saiu num jornal de Wisconsin, em 1870.",
                        "Do outro lado, conta-se que Elliott Stubb o criou em Iquique, em 1872, com limão de Pica.",
                        "Com clara de ovo ganha espuma e há quem o chame de Boston sour.",
                        "Com um fio de vinho tinto por cima, vira New York sour." } },

                new Drink { id = "cosmopolitan", name = "Cosmopolitan", glass = GlassType.Cocktail, method = Method.Shake, garnish = Garnish.LemonTwist, ice = false, liquid = C("#D8405A"), dilution = 25f,
                    parts = new[] { I("vodca cítrica", 40, 40, "#F6F6E8", "VODCA CITRON"), I("Cointreau", 15, 40, "#F8EFD2", "COINTREAU"), I("sumo de limão", 15, 0, "#CBDA78", "LIMÃO"), I("suco de cranberry", 30, 0, "#B01030", "CRANBERRY") },
                    description = "Vodca cítrica, Cointreau, limão e cranberry na taça de coquetel.",
                    flavor = "Frutado, ácido e elegante.", origin = "Estados Unidos", era = "Anos 1980",
                    source = "Wikipedia, \"Cosmopolitan (cocktail)\" (rev. 1384589911); IBA",
                    story = new[] {
                        "O Cosmo tem muitos pais: Provincetown, Minneapolis, Miami, San Francisco.",
                        "Em South Beach, Cheryl Cook diz tê-lo criado nos anos 1980 para quem queria segurar uma taça de martini.",
                        "Em Nova York, Toby Cecchini, do restaurante Odeon, é creditado pela versão que se popularizou, no fim daquela década.",
                        "Nos anos 1990, Madonna foi vista bebendo um, e o telefone dos barmen não parou.",
                        "Depois veio a série Sex and the City e o resto você imagina." } },

                new Drink { id = "espressomartini", name = "Espresso Martini", glass = GlassType.Cocktail, method = Method.Shake, garnish = Garnish.CoffeeBeans, ice = false, liquid = C("#3A2014"), dilution = 25f,
                    parts = new[] { I("vodca", 50, 40, "#F4F8F8", "VODCA"), I("licor de café", 30, 20, "#3A1C0C", "LICOR CAFÉ"), I("xarope de açúcar", 10, 0, "#F2E6C0", "XAROPE"), I("um espresso forte", 30, 0, "#2A140A", "ESPRESSO") },
                    description = "Vodca, licor de café e espresso fresco, batidos até formar creme.",
                    flavor = "Café intenso, doce e aveludado.", origin = "Londres, Inglaterra", era = "Anos 1980",
                    source = "Wikipedia, \"Espresso martini\" (rev. 1375733688); IBA",
                    story = new[] {
                        "Londres, anos 1980. O barman Dick Bradsell trabalhava bem ao lado da máquina de café.",
                        "Uma modelo pediu algo que a despertasse e a deixasse alta. Ele juntou vodca e café.",
                        "Quem era ela, Bradsell nunca disse. Há muitos palpites e nenhuma prova.",
                        "Não é um martini de verdade: não leva gim nem vermute. Só herdou a taça.",
                        "Nos anos 2020 voltou com força, para desespero de barmen com fila." } },

                new Drink { id = "manhattan", name = "Manhattan", glass = GlassType.Coupe, method = Method.Stir, garnish = Garnish.Cherry, ice = false, liquid = C("#8E3416"), dilution = 18f,
                    parts = new[] { I("uísque de centeio", 50, 45, "#B46A20", "RYE"), I("vermute tinto doce", 20, 16, "#6E1E18", "VERMUTE ROSSO"), I("1 gota de Angostura", 1, 44, "#5A1E12", "ANGOSTURA") },
                    description = "Uísque de centeio e vermute tinto, mexidos e servidos com cereja.",
                    flavor = "Encorpado, adocicado e picante.", origin = "Nova York, Estados Unidos", era = "Década de 1870 ou antes",
                    source = "Wikipedia, \"Manhattan (cocktail)\" (rev. 1386770405); IBA",
                    story = new[] {
                        "A lenda: um banquete no Manhattan Club, nos anos 1870, oferecido pela mãe de Winston Churchill.",
                        "Só que ela estava na França, grávida, naquela época. Então provavelmente é ficção.",
                        "Outro relato fala de um barman chamado Black, num bar perto da Houston Street, nos anos 1860.",
                        "As primeiras receitas conhecidas em livro são de 1884.",
                        "Na Lei Seca, usava-se uísque canadense, o que havia. O clássico pede centeio." } },

                new Drink { id = "vinhotinto", name = "Vinho Tinto", glass = GlassType.Wine, method = Method.Pour, garnish = Garnish.None, ice = false, liquid = C("#5E0A18"), dilution = 0f,
                    parts = new[] { I("vinho tinto", 150, 13, "#5E0A18", "TINTO") },
                    description = "Uma taça de tinto, aberta e servida à mesa.",
                    flavor = "Frutas escuras, taninos e um toque de madeira.", origin = "Cáucaso e Oriente Próximo", era = "Desde c. 6000 a.C.",
                    source = "Wikipedia, \"History of wine\" (rev. 1366200680)",
                    story = new[] {
                        "Os vestígios mais antigos de vinho conhecidos estão na Geórgia, de cerca de 6000 antes de Cristo.",
                        "Na Armênia, a caverna Areni-1 guarda uma vinícola de cerca de 4100 antes de Cristo.",
                        "Fenícios e gregos espalharam a vinha pelo Mediterrâneo; os romanos a transformaram em grande comércio.",
                        "Na Idade Média, mosteiros mantiveram vinhedos para a missa, e a garrafa com rolha, no século XVII, permitiu envelhecer.",
                        "No século XIX a filoxera quase acabou com os vinhedos europeus, salvos por enxertos em raízes americanas." } },
            };
        }
    }
}
