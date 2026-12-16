namespace Rancho
{
    /// <summary>Um causo: titulo + falas (cada fala aparece num balao, uma depois da outra).</summary>
    public struct Causo
    {
        public string title;
        public string[] lines;
        public Causo(string title, params string[] lines) { this.title = title; this.lines = lines; }
    }

    /// <summary>Causos, piadas e comentarios do Ferdinando (jeito de roca mineira).</summary>
    public static class CausosData
    {
        public static readonly Causo[] All =
        {
            new Causo("A Vaca Fiada",
                "Tive uma vaca chamada Mimosa, sô, tão esperta que aprendeu a abrir a porteira sozinha.",
                "Um dia ela sumiu. Fui procurar e achei a bicha lá no armazém do seu Zé, comprando sal.",
                "O pior, uai: ela comprou fiado, no MEU nome!",
                "Até hoje o seu Zé me cobra a conta da vaca."),

            new Causo("O Dourado do Tamanho da Canoa",
                "Uma vez eu pesquei um dourado tão grande que, quando puxei, o rio baixou um palmo.",
                "Tive que chamar três compadres pra ajudar a tirar o bicho d'água.",
                "Quando abrimos a barriga dele, tinha a minha isca lá dentro, a que eu tinha perdido na semana passada!",
                "Isso é que é peixe honesto, sô: devolveu até o anzol."),

            new Causo("O Galo Gripado",
                "Compadre Tião tinha um galo tão pontual que a vila inteira acertava o relógio pelo canto dele.",
                "Um dia o galo amanheceu gripado e cantou rouco. Ninguém acordou.",
                "Foi o único dia da história em que o padre começou a missa sozinho.",
                "Desde então o Tião dá chá de limão pro galo toda sexta-feira."),

            new Causo("O Saci e o Chapéu",
                "Meu avô jurava que pegou um saci dentro de uma garrafa.",
                "O bichinho pediu: 'solta eu, que eu te faço uma gentileza!'",
                "Vô soltou. O saci pegou o cachimbo dele e sumiu num redemoinho.",
                "Vô ficou bravo, mas disse: 'pelo menos não levou o chapéu'. Aí o chapéu voou atrás."),

            new Causo("A Mula Sem Cabeça",
                "Vi a mula sem cabeça uma noite, na estrada, soltando fogo pelas ventas.",
                "Corri tanto que só parei dentro de casa, debaixo da cama, com o cachorro.",
                "Depois fiquei pensando: sem cabeça, como é que ela enxergava a estrada?",
                "Fiquei com raiva, sô. A mula passou sem cabeça e quem perdeu a cabeça fui eu."),

            new Causo("O Lobisomem Vegetariano",
                "Contavam que um lobisomem rondava a fazenda do Nhô Quim. Todo mundo trancou a porta.",
                "Nhô Quim ficou de tocaia a noite inteira com a espingarda.",
                "De manhã acharam o estrago: o bicho tinha comido a horta toda, e nem uma galinha.",
                "Nhô Quim suspirou: 'pelo menos é lobisomem de dieta'."),

            new Causo("O Cavalo Que Entendia Tudo",
                "Tive um cavalo, o Trovão, que entendia tudo que eu falava.",
                "Falei: 'Trovão, vamo pra cidade'. Ele foi. Falei: 'volta pra casa'. Ele voltou.",
                "Aí eu arrisquei: 'Trovão, me empresta um dinheiro'.",
                "Ele fingiu que não entendeu. Esperto igual gente."),

            new Causo("A Cobra e o Doutor",
                "Compadre Tonico foi picado por uma cobra e chegou no doutor branco de susto.",
                "'Doutor, me picou uma cobra!' O doutor: 'Onde?'",
                "'No pasto do seu Joaquim, doutor, perto do córrego!'",
                "'Eu quero saber onde no CORPO, homem!' 'Ah, isso eu não vi, tava correndo.'"),

            new Causo("A Sogra e o Rio",
                "Minha sogra caiu no rio e eu gritei: 'cuidado, tem jacaré!'",
                "Ela saiu da água mais rápido que foguete de São João.",
                "Depois me olhou feio e disse: 'aqui nunca teve jacaré'.",
                "Eu disse: 'agora tem, dona Zefa. A senhora nadou tão bonito que eles vieram ver.'"),

            new Causo("O Pé de Feijão da Vizinha",
                "A vizinha plantou um feijão que cresceu tanto, mas tanto, que passou das nuvens.",
                "O filho dela subiu pra colher e ficou três dias lá em cima.",
                "Voltou com um saco de feijão e uma conta na mão.",
                "Era do São Pedro: 'taxa de nuvem'. Até no céu tem imposto, sô."),

            new Causo("O Burro Teimoso",
                "Meu burro era tão teimoso que, quando ele não queria andar, nem carroça de cenoura mexia.",
                "Um dia gritei: 'ANDA, burro!' Ele virou a cabeça e me olhou bem devagar.",
                "Burro não fala, sô, mas aquele olhar falou tudo.",
                "No fim fui eu que andei, empurrando ele."),

            new Causo("O Doutor e o Cavalo Manso",
                "Chegou um doutor da cidade e perguntou pro Tonho: 'esse cavalo é manso?'",
                "'Manso demais, doutor. O problema é só quando ele vê o curral.'",
                "O doutor montou e o cavalo disparou como bala de espingarda.",
                "Quando parou, o doutor reclamou: 'você disse que era manso!' E o Tonho: 'Manso é. Curral é que é perto.'"),

            new Causo("O Ovo de Ouro",
                "Minha galinha Pintada pôs um ovo dourado uma vez. Fui trocar na venda.",
                "O dono mordeu o ovo e quebrou o dente: era ouro puro!",
                "Ele me devolveu a cachaça e ainda pagou o dentista.",
                "Só que a galinha nunca mais pôs. Acho que ficou com vergonha de ficar famosa."),

            new Causo("O Frio de Minas",
                "Aqui em Minas já fez um frio tão grande que as palavras congelavam no ar.",
                "A gente tinha que esquentar a conversa no fogão pra poder ouvir.",
                "Teve um dia que o cumpadi Nenê me xingou, e eu só fui ouvir o xingamento na primavera!",
                "Ainda bem que eu já tinha esquecido a raiva."),

            new Causo("O Calor de Janeiro",
                "Fazia tanto calor que a vaca dava leite já fervido.",
                "O Zé queimou a mão três vezes na ordenha e desistiu.",
                "Daí pegou um balde e foi vender pra cidade como 'leite pronto pro café'.",
                "Ficou rico, sô. Só deu problema com o sorvete: derretia antes de sair do pote."),

            new Causo("O Milho Gigante",
                "Plantei um milho tão alto que a espiga furou as nuvens.",
                "Com o sol forte lá em cima, a pipoca estourava sozinha no pé.",
                "Choveu pipoca na fazenda dos vizinhos por três dias seguidos.",
                "O povo da cidade ainda chama aquilo de 'Dia da Pipoca'. A criançada comeu até enjoar."),

            new Causo("A Abóbora do Tamanho de Casa",
                "Colhi uma abóbora tão grande que a Marcolina morou dentro dela uma semana.",
                "Pendurou cortina, fez cama, até colocou um tapetinho na porta.",
                "Quando fui cortar, ela gritou: 'pelo amor de Deus, não corta a sala!'",
                "Acabou que a gente comeu o quarto e deixou a sala pra decorar."),

            new Causo("O Cachorro Matemático",
                "Meu cachorro Biscoito sabe contar: eu pergunto 'dois mais dois?' e ele late quatro vezes.",
                "Seu Nonô quis testar: 'quanto é três vezes três?'",
                "Biscoito deitou no chão e dormiu.",
                "Seu Nonô disse: 'errou!' Eu falei: 'não errou, só não faz conta pra quem é mão de vaca'."),

            new Causo("A Lua na Poça",
                "Zé Pinga voltava do bar e viu a lua refletida na poça d'água.",
                "Falou: 'ô lua, vem cá!' e se abaixou pra pegar. Caiu de cabeça.",
                "Levantou todo molhado e disse: 'pelo menos agora ela tá comigo'.",
                "De manhã acordou abraçado com uma lata de lixo prateada. Foi o namoro mais curto da vila."),

            new Causo("A Pescaria do Padre",
                "O padre foi pescar o dia inteiro e não pegou nem lambari.",
                "Perto dele, um menino tirou três tucunarés um atrás do outro.",
                "O padre perguntou: 'meu filho, como você faz?' O menino: 'o senhor reza alto demais, assusta os peixes'.",
                "O padre ficou quieto e, no fim, descobriu que o menino pescava com rede."),

            new Causo("O Fiado do Seu Zé",
                "Seu Zé do armazém tinha uma placa na porta: 'Fiado só amanhã'.",
                "Fui lá toda semana pedir fiado. Toda semana ele dizia: 'só amanhã'.",
                "Um dia perguntei: 'seu Zé, quando é que amanhã chega?'",
                "Ele respondeu: 'chega quando o senhor pagar a conta velha'. Aí eu entendi: amanhã nunca chega!"),

            new Causo("O Copo de Tudo",
                "Chegou um turista aqui na fazenda e pediu um café. Servi no copo de requeijão.",
                "Ele disse: 'isso é um copo de geleia'.",
                "Eu expliquei: 'é copo de tudo, sô: de café, de leite, de vinho e de viagem'.",
                "Mineiro nunca joga copo fora. Ele só muda de função."),

            new Causo("O Trem do Trem",
                "Mineiro chama tudo de 'trem'. Uma vez o cumpadi pediu: 'passa o trem aí'.",
                "O outro passou a faca. 'Não, o outro trem!' Passou o sal.",
                "'Não, o trem do trem!' Passou a colher, o garfo, o prato e a mesa.",
                "No fim o homem só queria o guardanapo. Comeu com a mão mesmo."),

            new Causo("O Pão de Queijo Voador",
                "Minha vó fazia pão de queijo tão leve que levantava voo da assadeira.",
                "A gente colocava uma pedra em cima da bandeja pra não fugir.",
                "Um dia ventou forte, levou o tabuleiro inteiro e caiu no quintal do vizinho.",
                "Ele agradeceu pelo café da manhã e ainda perguntou se tinha mais."),

            new Causo("A Cobra Pontual",
                "Matei uma cobra grande lá no brejo e achei um relógio dentro dela.",
                "Ainda funcionando, marcando a hora certinha!",
                "Era a única cobra pontual da região, sô.",
                "Passei o dia tentando devolver o relógio pro dono e cheguei atrasado na janta."),

            new Causo("O Bode Comilão",
                "Meu bode comeu a gravata do doutor Ernesto no dia da festa.",
                "O doutor gritou: 'esse bode vai me pagar!'",
                "Aí o bode comeu a conta, o recibo e o chapéu do doutor.",
                "O doutor desistiu e disse: 'pelo menos é bode que respeita documento: fez questão de engolir tudo'."),

            new Causo("A Chuva de Lambari",
                "Uma noite choveu tanto que choveram lambaris do céu. Juro por tudo que é santo!",
                "De manhã o quintal tava prateado de peixe.",
                "Vó falou: 'Deus mandou o almoço'.",
                "O problema foi o tempero: choveu peixe, mas não choveu limão."),

            new Causo("O Queijo da Tia Lurdes",
                "Minha tia vendia um queijo tão bom que ninguém conseguia comprar.",
                "Ela mesma comia tudo antes de levar pra venda.",
                "Um dia vendeu um pedaço pro padre, que provou e disse: 'esse queijo é divino!'",
                "Ela respondeu: 'então reza por mim, que o preço é esse'. O padre rezou uma semana e voltou pra comprar outro."),

            new Causo("A Sopa de Pedra",
                "Chegou um tropeiro lá em casa dizendo que sabia fazer sopa de pedra.",
                "Minha mãe pôs a panela no fogo, água e a pedra. 'Ficaria melhor com um pouco de sal', disse ele.",
                "Depois pediu uma cenoura, depois uma batata, depois um pedacinho de toucinho.",
                "No fim a sopa ficou uma delícia e a pedra voltou pra estrada, limpinha. Ele levou só a pedra e a janta."),

            new Causo("O Relógio de Sol",
                "Meu cumpadi comprou um relógio de sol na feira, todo orgulhoso.",
                "À noite perguntei: 'que horas são?' Ele disse: 'não sei, só funciona de dia'.",
                "'E de dia, serve pra quê?' perguntei.",
                "'Pra ver se o sol tá de acordo com o relógio'. Nunca vi tanta fé numa peça de pedra."),

            new Causo("A Galinha Entrevistada",
                "Veio um jornalista da cidade entrevistar a galinha mais velha do sítio.",
                "Perguntou: 'qual o segredo pra viver tanto?' A galinha respondeu: 'có-có-có'.",
                "O jornalista escreveu: 'nunca atravessar a estrada'.",
                "Saiu no jornal e a galinha ficou famosa. Passou a cobrar pelo cacarejo."),

            new Causo("O Casamento do Tonico",
                "Tonico ficou tão nervoso no casamento que, quando o padre perguntou 'aceita?', ele respondeu...",
                "...'aceito um cafezinho'.",
                "O povo riu. A Maria disse: 'ele também aceita casar, mas primeiro o café!'",
                "O casamento durou quarenta anos e nunca faltou café fresco na casa deles."),

            new Causo("O Gato e o Rato Sócios",
                "Tinha um gato e um rato que viviam juntos no paiol.",
                "Combinaram assim: o rato vigiava o milho de dia e o gato de noite.",
                "Deu tão certo que o milho nunca acabava, e o dono ficou desconfiado.",
                "Descobriu: os dois estavam vendendo milho na beira da estrada. Eram sócios."),

            new Causo("O Pedido da Comadre",
                "Comadre Lourdes viu uma estrela cadente e fez um pedido: 'que o milho dê bonito'.",
                "No dia seguinte o milho nasceu pronto, de pé, com a espiga cheia.",
                "Ela falou: 'dessa vez pedi pouco'. Pediu então uma carroça nova.",
                "No outro dia apareceu a carroça do vizinho na porta dela. Sem o cavalo, claro."),

            new Causo("O Maior Preguiçoso",
                "Teve um moço chamado Quirino, o maior preguiçoso da região.",
                "Arrumaram um emprego pra ele: vigia, só ficar sentado.",
                "Ele aceitou, mas pediu aumento no primeiro dia.",
                "Disse: 'ficar parado cansa mais que trabalhar!' Pediu demissão no segundo, de tão exausto."),

            new Causo("O Sol e a Lua",
                "Vovó contava que o Sol e a Lua brigaram um dia.",
                "A Lua dormia de dia e o Sol roncava de noite, ninguém se entendia.",
                "Fizeram a paz: um trabalha de dia, o outro de noite.",
                "Só se encontram no eclipse, pra tomar café. Por isso o eclipse é rápido: o café esfria."),

            new Causo("O Homem que Vendeu o Vento",
                "Seu Maneco vendeu o vento pra um turista que passava por aqui.",
                "Disse: 'é vento de qualidade, sopra só pra fora'. Cobrou caro.",
                "O turista levou pra casa um ventilador, que era o que Maneco tinha no balcão.",
                "Quando a pilha acabou, ele voltou reclamando. Maneco: 'vento bom precisa de pilha nova'."),

            new Causo("O Carro de Boi Lento",
                "O carro de boi do seu Nhô era tão devagar que um dia uma tartaruga passou por ele.",
                "Ela buzinou, olhou pra trás e falou: 'desculpa, tô com pressa'.",
                "Seu Nhô respondeu: 'imagina, tem pressa não, que o lugar não sai daí'.",
                "A tartaruga chegou antes e ainda deu bom dia pra gente na volta."),

            new Causo("O Mágico do Circo",
                "Chegou um circo na vila e o mágico fez sumir a minha carteira.",
                "Falou: 'abracadabra!' e a carteira desapareceu na frente de todo mundo.",
                "Eu pedi: 'agora faz aparecer, moço'.",
                "Ele coçou a cabeça e disse: 'isso eu ainda não aprendi'."),

            new Causo("O Curandeiro",
                "Chegou um curandeiro vendendo xarope que curava tudo, ô se curava!",
                "Seu Nicanor comprou: 'cura dor de dente?' 'Cura!' 'Dor de barriga?' 'Cura!'",
                "'E dívida?' perguntou o Nicanor.",
                "O curandeiro limpou a garganta: 'aí já é outra história, meu amigo'."),

            new Causo("O Colchão de Palha",
                "Dormi num colchão de palha tão duro que acordei com o formato da palha estampado nas costas.",
                "Minha mulher disse: 'agora você é um espantalho legítimo'.",
                "Passei três dias no milharal e os passarinhos não chegaram perto.",
                "Fui o primeiro espantalho da região com direito a almoço."),

            new Causo("A Procissão do Pato",
                "Numa procissão aqui da vila, um pato entrou na frente de todo mundo e foi liderando.",
                "O padre falou: 'é um sinal! O pato é santo!'",
                "No fim ele entrou na igreja e foi direto pra mesa de bolo.",
                "Ganhou o título de Pato Santo da paróquia e comeu cinco fatias."),

            new Causo("A Galinha Tagarela",
                "Minha galinha pôs um ovo e saiu cacarejando pela fazenda inteira.",
                "O vizinho veio perguntar: 'o que ela tem?'",
                "Eu expliquei: 'ela quer elogio'. Fui lá e disse: 'bom ovo, dona!'",
                "Ela se calou na hora e pôs outro. Elogio faz bem até pra galinha."),

            new Causo("O Tropeiro e a Lua",
                "Um tropeiro viajava de noite com a lua cheia no céu.",
                "Achou que era uma moeda enorme e saiu correndo atrás.",
                "Correu a noite toda, atravessou três morros e amanheceu no mesmo lugar.",
                "Disse depois: 'essa moeda nem com mula se alcança'."),

            new Causo("A Dentadura do Vô",
                "Meu vô perdeu a dentadura no pasto e ficou três dias sem comer direito.",
                "Um boi achou, pôs na boca e saiu pastando com um sorriso de orelha a orelha.",
                "O boi ficou famoso: o único boi que sorria em foto.",
                "Vô só pediu: 'devolve, que domingo tem feijoada'. O boi relutou, mas devolveu."),

            new Causo("O Mel de Doce de Leite",
                "Seu Tião tinha uma colmeia onde as abelhas faziam mel de vários sabores.",
                "Mel de laranja, de café, e o mais famoso: mel de doce de leite.",
                "Veio um cientista da capital perguntar o segredo.",
                "Seu Tião respondeu: 'eu só dou doce de leite pras abelhas comerem'. O cientista foi embora com o doce."),

            new Causo("O Valentão Medroso",
                "O Tenório, valentão da vila, dizia que não tinha medo de nada.",
                "A gente combinou: numa noite o Chico se vestiu de assombração com um lençol.",
                "Tenório correu tão rápido que bateu o recorde da vila.",
                "No dia seguinte disse: 'eu não corri de medo, corri pra fazer exercício'. Todo mundo concordou, por educação."),

            new Causo("O Sapo Cantor",
                "Tinha um sapo no brejo que cantava ópera de madrugada.",
                "A vila inteira fez um abaixo-assinado pra ele parar.",
                "Ele parou. Passou uma semana em silêncio e a vila toda sentiu falta.",
                "Fizeram outro abaixo-assinado pra ele voltar. Mineiro reclama, mas ama."),

            new Causo("O Doce da Vovó Sinhá",
                "Vovó Sinhá fazia um doce de leite que ninguém conseguia copiar.",
                "Um vizinho espionou pela janela e descobriu: ela mexia o tacho três horas e cantava.",
                "Ele tentou, mas cantava muito mal.",
                "O doce desandou e virou cola. Dizem que ele cola papel de parede com aquilo até hoje."),

            new Causo("A Goteira da Dona Raimunda",
                "Dona Raimunda tinha uma goteira que pingava no meio da sala.",
                "Um conhecido perguntou: 'por que a senhora não conserta o telhado?'",
                "'Quando chove, não dá pra consertar', ela explicou.",
                "'E quando faz sol?' 'Aí não tem goteira, sô!' Fiquei sem resposta."),

            new Causo("O Compadre Mentiroso",
                "Cumpadi Nenê era o maior contador de lorota da região.",
                "Um dia disse: 'vi um jacaré voando'. Ninguém acreditou. 'Tá, não voava, saltava alto'.",
                "'Tá, só andava pelo pasto.' 'Tá, era um lagarto.' 'Tá, era uma lagartixa.'",
                "O povo falou: 'essa a gente acredita'. Nunca vi mentira tão bem negociada."),

            new Causo("A Sombra do Lenhador",
                "O lenhador Zequinha tinha um machado tão afiado que cortava até sombra de árvore.",
                "Cortou a sombra de uma mangueira, e ela caiu no chão, inteirinha.",
                "O povo passou semanas pisando nela pra sentir o fresco.",
                "O Zequinha vendia sombra por metro. Ficou rico e comprou um chapéu."),

            new Causo("A Escola do Juquinha",
                "Juquinha voltou da escola e o pai perguntou: 'o que você aprendeu hoje?'",
                "'Que a professora não sabe nada, pai.'",
                "'Como assim, menino?' 'Ficou o dia inteiro perguntando coisa pra gente!'",
                "O pai suspirou: 'esse menino vai ser doutor ou político'."),

            new Causo("O Dia Sem Café",
                "Na fazenda do compadre Tonho acabou o café um dia.",
                "As vacas pararam de dar leite, o galo parou de cantar, o rio quase parou de correr.",
                "Só voltou tudo ao normal quando o Tonho chegou da venda com um pacote.",
                "Mineiro sem café é igual carro sem gasolina: vira escultura."),

            new Causo("O Espantalho Feio",
                "Seu Juca fez um espantalho tão feio que até o milho se assustou.",
                "Os pés de milho arrepiaram de susto e as espigas estouraram no pé.",
                "Colhemos pipoca sem acender fogo!",
                "Seu Juca patenteou o espantalho. Até hoje cobra royalty de pipoqueiro."),

            new Causo("O Taco Torto",
                "Esse taco aqui já nasceu torto, sô. Ou fui eu que entortei jogando contra uma vaca, não lembro.",
                "Dizem que quem joga com ele erra a caçapa, mas acerta o destino.",
                "Já errei muita caçapa na vida. Nunca errei o caminho de casa.",
                "Por isso nunca troquei de taco. Ele é torto, mas é de confiança."),

            new Causo("A Bola de Esterco",
                "Dizem que na cidade a bola de bilhar é de marfim, né? Aqui no rancho é de esterco.",
                "Mas o campeonato é bem mais disputado: ninguém quer perder, ninguém quer pegar na bola.",
                "Eu já falei pra Dona Maria que o requinte tá no cheiro.",
                "Ela me deu uma vassourada e disse: 'requinte é lavar a mão antes do almoço'."),

            new Causo("O Ovo que Virou Bola",
                "Já viu galinha dando palpite em jogo de sinuca? Aqui no rancho tem.",
                "Cai ovo no feltro, cai outro, e quando completa cinco, uma bola de esterco brota do nada.",
                "Os cientistas vieram estudar e foram embora perdidos.",
                "Eu só falei: 'vocês ficam aí se perguntando, que eu vou fazer minha jogada'."),

            new Causo("A Boiada na Estrada",
                "Uma vez a boiada parou o trânsito da estrada por quatro horas.",
                "Chegou um moço de carro chique buzinando: 'sai da frente, boi!'",
                "O boi líder olhou pra ele, pra buzina, e deitou no meio da pista.",
                "O moço desligou o carro e ficou admirando a paisagem. Voltou outro homem."),

            new Causo("O Fantasma do Paiol",
                "Contavam que o paiol velho era assombrado por um fantasma que fazia barulho de noite.",
                "Eu fui lá de lamparina, corajoso, e ouvi: 'ôôôôô...'",
                "Era o Bastião, perdido, dormindo no feno. Nós dois nos assustamos e pulamos juntos pela janela.",
                "O paiol ficou sem assombração. Os dois fantasmas fugiram abraçados."),

            new Causo("O Cacho de Banana do Sinhozinho",
                "O Sinhozinho plantou uma bananeira que dava cachos de duzentas bananas.",
                "Um dia o cacho ficou tão pesado que a bananeira deitou e fez um túnel.",
                "As crianças da vila passaram a brincar de trem naquele túnel.",
                "O prefeito veio inaugurar. Sinhozinho só queria saber quem ia colher."),

            new Causo("O Vento Forte",
                "Um dia ventou tanto na roça que o milho voou da plantação.",
                "A gente ficou do outro lado da cerca pegando o milho que caía do céu.",
                "Colheu em dobro, e o vizinho ainda deu parabéns pela 'colheita aérea'.",
                "Só não gostei de ver minha cueca no varal do vizinho do outro lado do morro."),

            new Causo("A Vaca Que Estudou",
                "A vaca da dona Cecília aprendeu a ler olhando o rótulo do pacote de sal.",
                "No começo só mugia, mas depois começou a ler em voz alta, devagar.",
                "Leu o contrato do aluguel do pasto e descobriu que o dono estava cobrando a mais.",
                "Dona Cecília diz que foi a vaca que ensinou ela a negociar. Hoje a vaca é advogada do sítio."),

            new Causo("O Pintinho Metido",
                "Nasceu um pintinho na granja que se achava águia.",
                "Subiu no telhado, abriu as asas e se jogou, com uma pose digna de ave de rapina.",
                "Caiu em cima do cachorro, que nem acordou.",
                "O pintinho levantou, ajeitou a pena e disse: 'foi proposital'."),

            new Causo("A Panela de Barro da Dona Antônia",
                "Dona Antônia tinha uma panela de barro de duzentos anos que passava de geração em geração.",
                "Dizia que a comida ficava boa porque a panela guardava o tempero das avós.",
                "Um dia o neto quebrou a panela. Ela olhou os cacos, suspirou...",
                "...e falou: 'tá bom, agora a gente tem duzentos anos de tempero espalhados pela cozinha'."),

            new Causo("O Violeiro e a Onça",
                "Seu Alcides era violeiro e foi tocar numa festa no meio da mata.",
                "Pelo caminho uma onça veio e se deitou na frente dele, escutando a música.",
                "Ele tocou a noite toda e ela foi dormir sorrindo.",
                "De manhã acordou e viu que ela tinha comido o chapéu. Falou: 'foi gorjeta'.")
        };

        // ---- falas curtas de reacao ----
        public static readonly string[] Greeting =
        {
            "Bem-vindo ao rancho, sô! Pega o taco aí e vê se não envergonha a casa.",
            "Uai, chegou! Senta que o jogo é bom, mas o causo é melhor. Aperta T que eu conto um.",
            "Tá pronto pra perder, cumpadi? Brincadeira! Só um tiquinho.",
            "Eita, visita! Já passei o café. A partida vai ser boa."
        };

        public static readonly string[] PlayerPot =
        {
            "Eita! Essa foi boa, hein!",
            "Uai, sô, tá com sorte de principiante!",
            "Caçapou! Vou ter que caprichar.",
            "Trem bão! Faz de novo.",
            "Nó! Nem eu faria melhor... quer dizer, faria, mas essa foi bonita."
        };

        public static readonly string[] PlayerMiss =
        {
            "Ih, foi longe, hein!",
            "Errou, mas errou com estilo.",
            "Calma, sô, bola não foge. Só se a vaca comer.",
            "Passa a vez, cumpadi. Agora o mestre joga!",
            "Quase! Quase só serve pra ferradura."
        };

        public static readonly string[] PlayerScratch =
        {
            "Eita, a branca foi pro buraco! Isso é falta, sô.",
            "Uai, a branca fugiu! Ela tava cansada de apanhar.",
            "Menos um ponto! A branca nem avisou que ia sair."
        };

        public static readonly string[] OppPot =
        {
            "Tá vendo? É assim que se faz!",
            "Caçapou! Deixa eu me exibir mais um pouco.",
            "Mais um pra conta do Ferdinando!",
            "Trem bão demais da conta!"
        };

        public static readonly string[] OppMiss =
        {
            "Ih, o taco tá torto hoje... ele sempre tá, na verdade.",
            "Errei, uai! Foi o vento. Dentro de casa. Tem vento sim.",
            "Foi a mosca que pousou na bola, sô!",
            "Tudo bem, errar é humano. Eu sou humano, né?"
        };

        public static readonly string[] OppScratch =
        {
            "Opa, a branca caiu! Foi de propósito, juro.",
            "Essa não valeu, o buraco que chegou perto!"
        };

        public static readonly string[] HumanWins =
        {
            "Você ganhou, sô! Vou chamar de sorte de principiante... mas parabéns!",
            "Venceu! Amanhã tem revanche e eu trago o café.",
            "Tá bom, tá bom, você jogou bonito. Mas o causo é meu e continua sendo!"
        };

        public static readonly string[] FerdinandoWins =
        {
            "Ganhei, uai! Mas foi no sufoco, viu?",
            "É o taco torto que dá sorte, sô! Quer tentar de novo?",
            "Perdeu, cumpadi! Mas perder com café é mais gostoso."
        };

        public static readonly string[] Draw =
        {
            "Empatou! Vamo tirar no palitinho ou eu conto outro causo?"
        };
    }
}
