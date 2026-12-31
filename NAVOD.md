# Google Search Console – příručka pro administrátora

[English](GUIDE.md) · **Čeština**

Modul **Google Search Console Dashboard** zobrazuje přímo v administraci, jak si web vede ve vyhledávání Google:

- kolikrát se web ve výsledcích zobrazil a kolikrát na něj lidé klikli,
- na jaké dotazy ho lidé našli a které stránky přivádějí nejvíc návštěvníků,
- z jakých zemí a zařízení lidé hledají,
- co na webu vylepšit: dotazy, které jsou kousek od první strany výsledků, a stránky, na které lidé klikají méně, než by odpovídalo jejich pozici,
- co se změnilo proti předchozímu období nebo proti loňsku: které dotazy a stránky rostou, klesají, přibyly nebo zmizely,
- na které dotazy se zobrazuje víc stránek webu najednou a navzájem si konkurují (kanibalizace),
- podrobnosti o jedné stránce nebo jednom dotazu,
- jak web vidí robot a co na stránkách opravit: nefunkční stránky a odkazy, titulky, popisy, nadpisy, strukturovaná data a skóre webu (SEO audit),
- které publikované stránky má Google v indexu a proč ostatní ne (indexace),
- jak rychle se vybrané stránky načítají skutečným návštěvníkům a v testu Lighthouse (rychlost stránek),
- co opravit nejdřív: problémy ze všech kontrol v jednom seznamu seřazeném podle dopadu a souhrnné SEO skóre webu (SEO úkoly),
- jak se návštěvnost z vyhledávání vyvíjí v delším horizontu než 16 měsíců, které uchovává Google (historie).

Volitelně umí tato data ukázat i jako widgety na úvodní stránce administrace a přímo v editoru stránky, kterou právě upravujete.

Modul data jen čte. Nic v Search Console nemění a neodesílá do Googlu žádné stránky (měření rychlosti jen posílá službě PageSpeed Insights adresy stránek, které chcete změřit). Jedinou výjimkou je odeslání sitemapy, které musíte v nastavení výslovně povolit (kapitola 11).

Technické podrobnosti pro vývojáře jsou v [README.cs.md](README.cs.md).

---

## 1. Než začnete

Budete potřebovat:

- přístup do administrace webu s rolí **Administrator** (nebo s oprávněními popsanými v kapitole 17),
- web ověřený v **Google Search Console** a v něm oprávnění **Vlastník**, abyste mohli přidat přístup pro web,
- Google účet s přístupem do **Google Cloud Console**,
- zapnutý modul **Google Search Console Dashboard** v **Konfigurace → Funkce** (Features). Pro widgety na úvodní stránce zapněte také **Google Search Console – widgety dashboardu**, pro panel v editoru obsahu **Google Search Console – panel v editoru obsahu**, pro procházení webu **Google Search Console – SEO audit webu**, pro kontrolu indexace **Google Search Console – indexace** pro měření rychlosti **Google Search Console – rychlost stránek** pro souhrnný seznam úkolů **Google Search Console – SEO úkoly** a pro dlouhodobou historii **Google Search Console – historie metrik**.

Modul je zdarma (licence MIT) a nevyžaduje licenční klíč.

## 2. Příprava v Googlu

Web se k Search Console připojuje přes takzvaný **servisní účet** (v administraci *účet služby*): technický účet Googlu, který má do dat vašeho webu přístup jen pro čtení.

### Krok 1: servisní účet a klíč

1. Otevřete [Google Cloud Console](https://console.cloud.google.com/) a vyberte nebo vytvořte projekt.
2. V **API a služby → Knihovna** vyhledejte **Google Search Console API** a klikněte na **Povolit**.
3. V **IAM a administrace → Servisní účty** klikněte na **Vytvořit servisní účet**, zadejte název (třeba *web-search-console*) a dokončete průvodce. Žádné role v projektu nepotřebuje.
4. Otevřete vytvořený účet, záložku **Klíče** → **Přidat klíč → Vytvořit nový klíč** → typ **JSON**. Stáhne se soubor `.json`.
5. Zapamatujte si e-mail servisního účtu (vypadá jako `web-search-console@nazev-projektu.iam.gserviceaccount.com`).

> Soubor s klíčem je heslo k datům vašeho webu. Neposílejte ho e-mailem ani ho nenechávejte ve sdílených složkách. Po vložení do administrace ho z počítače smažte.

Pokud už máte servisní účet pro jinou službu Googlu (třeba Google Analytics), můžete použít stejný projekt i účet. Stačí v projektu povolit i Google Search Console API a přidat servisní účet do Search Console (krok 2).

### Krok 2: přístup k webu v Search Console

1. V [Google Search Console](https://search.google.com/search-console) vyberte vlevo nahoře svůj web (property).
2. Otevřete **Nastavení → Uživatelé a oprávnění** a klikněte na **Přidat uživatele**.
3. Zadejte e-mail servisního účtu z kroku 1 a oprávnění **Omezené** (stačí pro čtení dat) nebo **Úplné**. Úplné oprávnění je potřeba jen pro odesílání sitemap z modulu (kapitola 11).

### Krok 3: adresa property

V nastavení modulu budete potřebovat přesný název property tak, jak ho zobrazuje Search Console v nabídce webů vlevo nahoře:

| Typ property v Search Console | Co zadat do nastavení |
| --- | --- |
| **Doména** (např. `example.cz`, zahrnuje všechny subdomény a http i https) | `sc-domain:example.cz` |
| **Předpona adresy URL** (např. `https://www.example.cz/`) | přesnou adresu včetně `https://` a případného `www`, například `https://www.example.cz/` |

> Adresa musí přesně odpovídat property. `https://example.cz/` a `https://www.example.cz/` jsou pro Search Console dvě různé property. Koncové lomítko doplní modul sám.

## 3. Nastavení modulu

Otevřete **Nastavení → Integrace → Google Search Console**.

| Pole | Co zadat |
| --- | --- |
| **Povolit modul Google Search Console** | Zaškrtněte. Bez toho se data nenačítají. |
| **URL webu ve Search Console** | Property z kroku 3, například `https://www.example.cz/` nebo `sc-domain:example.cz`. |
| **Klíč účtu služby (JSON)** | Otevřete stažený soubor s klíčem (třeba v Poznámkovém bloku), zkopírujte celý obsah a vložte ho sem. |
| **Zobrazované období (dny)** | Kolik dní zpět přehled ukazuje, 7 až 480 (výchozí 30). Search Console uchovává data 16 měsíců. |
| **Značkové dotazy (regulární výraz)** | Nepovinné. Jak lidé hledají přímo vaši firmu nebo web, včetně překlepů. Varianty oddělte svislou čarou `\|`, `(?i)` na začátku vypne rozlišování velkých a malých písmen. Příklad: `(?i)novak\|nowak\|novák stavby`. Po vyplnění přehledy nabídnou výběr značkových a neznačkových dotazů (kapitola 4). |

Po uložení se klíč uloží **šifrovaně** a už se nikdy nezobrazí. Místo něj uvidíte modrou zprávu **Klíč je uložen (šifrovaně)** s e-mailem servisního účtu.

- **Ponechat klíč:** pole nechte prázdné.
- **Vyměnit klíč:** vložte nový obsah JSON.
- **Odebrat klíč:** zaškrtněte **Odebrat uložený klíč**. Se zapnutým modulem to nejde, nejdřív modul vypněte.

### Otestování a uložení

- **Otestovat připojení** vyzkouší hodnoty, které jsou právě ve formuláři. Nemusíte je nejdřív ukládat. Výsledek se zobrazí jako vyskakovací zpráva, stejně jako ostatní zprávy administrace.
- **Uložit** nastavení uloží. Když je modul zapnutý, web hned vyzkouší i připojení a zobrazí výsledek: zelenou zprávu **Připojení k Google Search Console je funkční**, nebo žlutou zprávu s popisem problému (kapitola 18).
- Když je některé pole vyplněné špatně, zobrazí se pod ním červená chyba a **nic se neuloží**. Klíč v takovém případě vložte znovu, z bezpečnostních důvodů se do formuláře nevrací.
- Tlačítko **Zobrazit přehled** otevře přehled dat.

## 4. Přehled výkonu ve vyhledávání

Otevřete **Nástroje → Analytika → Google Search Console → Přehled**.

Nahoře je řádek záložek, stejný na všech stránkách Google Search Console: **Přehled**, **Příležitosti** (kapitola 5), **Srovnání** (kapitola 6) a **Kanibalizace** (kapitola 7). Za nimi následují záložky dalších částí, ale jen pokud je jejich funkce zapnutá: **Historie** (kapitola 14), **SEO audit** (kapitola 10), **Indexace** (kapitola 11), **Rychlost stránek** (kapitola 12) a **SEO úkoly** (kapitola 13). Záložkami se tak dostanete do všech částí bez menu. Stránky, které mají vlastní záložky (například Indexace: Stránky / Sitemapy), je mají pod popisem stránky.

Na prvních čtyřech záložkách je pod řádkem záložek výběr:

- **Období:** posledních 7, 28, 90, 180, 365 nebo 480 dní. Výchozí období se řídí nastavením modulu.
- **Typ vyhledávání:** **Web** (běžné vyhledávání, výchozí), **Obrázky**, **Videa**, **Zprávy** (záložka Zprávy ve vyhledávání Google), **Discover** (doporučené články v aplikaci Google a na mobilu) a **Google Zprávy** (news.google.com).
- **Dotazy** (jen když je v nastavení vyplněné pole **Značkové dotazy**): **Všechny dotazy**, **Značkové dotazy** (lidé hledali přímo vás) nebo **Neznačkové dotazy** (lidé hledali téma a našli vás). Neznačkové dotazy ukazují skutečný růst webu ve vyhledávání, nezávisle na tom, jak známá je značka.
- **Včetně čerstvých dat** (mimo záložku Srovnání): přehled skončí včerejškem místo 3 dny před dneškem. Data za poslední dny ještě nejsou úplná: v grafu jsou nakreslená přerušovanou čarou a nad přehledem je upozornění, od kterého dne se mohou ještě změnit.

> Při výběru značkových nebo neznačkových dotazů Google nezapočítá anonymizované dotazy (vzácné dotazy, které z důvodu ochrany soukromí nezveřejňuje). Součty jsou proto nižší než u všech dotazů a značkové a neznačkové dohromady nedají celkový počet.

Po změně klikněte na **Použít**. Při přepnutí mezi prvními čtyřmi záložkami zůstane vybrané období i typ vyhledávání. Ostatní části (Historie, SEO audit atd.) tento výběr nepoužívají.

U typů **Discover** a **Google Zprávy** Google neuvádí vyhledávací dotazy ani pozici. Tabulka dotazů je proto prázdná s vysvětlením a místo pozice se zobrazuje „—“.

**Karty nahoře** shrnují celé období:

| Údaj | Význam |
| --- | --- |
| **Celkem kliknutí** | kolikrát lidé ve výsledcích vyhledávání klikli na váš web |
| **Celkem zobrazení** | kolikrát se web ve výsledcích vyhledávání zobrazil |
| **Průměrné CTR** | podíl kliknutí na zobrazeních (kolik procent lidí, kteří web ve výsledcích viděli, na něj kliklo) |
| **Průměrná pozice** | průměrné umístění ve výsledcích; **nižší číslo je lepší** (1 = první výsledek) |

Pod každou kartou je období, za které čísla platí.

Dále přehled obsahuje:

- **Vývoj v čase:** graf kliknutí a zobrazení po dnech,
- **Nejlepší dotazy:** co lidé hledali, když web našli,
- **Nejlepší stránky:** které stránky webu přivádějí z vyhledávání nejvíc kliknutí,
- **Nejlepší země** a **Rozdělení podle zařízení** (počítač, mobil, tablet).

Tabulky ukazují 10 nejlepších řádků seřazených podle kliknutí. Kliknutím na dotaz nebo stránku otevřete její **detail** (kapitola 8).

### Proč období končí před dneškem

Google zpracovává data Search Console se zpožděním a údaje za poslední 2–3 dny jsou ještě neúplné. Přehled proto záměrně končí **3 dny před dneškem**, aby graf na konci nepadal k nule a součty nebyly podhodnocené. Pokud chcete vidět i nejnovější vývoj, zaškrtněte **Včetně čerstvých dat**.

Načtená data si web pamatuje **hodinu**, aby zbytečně nečerpal limit dotazů na Google. Po uložení nastavení se paměť vymaže.

## 5. Příležitosti

Otevřete **Nástroje → Analytika → Google Search Console → Příležitosti**, nebo na přehledu klikněte na záložku **Příležitosti**. Stránka z dat Search Console vybere, kde má smysl web vylepšit. Období a typ vyhledávání vyberete stejně jako na přehledu.

### Dotazy na dosah

Dotazy, na které se web zobrazuje průměrně na **8. až 20. pozici**, tedy na konci první nebo na druhé straně výsledků. Na druhou stranu se dívá málokdo, takže i malé zlepšení může přinést hodně návštěv.

- Sloupec **Potenciál** odhaduje, kolik kliknutí navíc by dotaz za stejné období přinesl, kdyby byl web na **3. pozici**.
- Tabulka je seřazená podle potenciálu, ukazuje nejvýše 50 dotazů a jen ty, které měly aspoň 20 zobrazení.

**Co s tím:** najděte stránku, která se na dotaz zobrazuje (ve Search Console nebo vyhledáním dotazu v Googlu), a doplňte do ní obsah, který dotaz přesně zodpovídá. Pomůže také použít dotaz v nadpisu a odkázat na stránku z jiných stránek webu.

### Nízké CTR vůči pozici

Stránky na **první straně výsledků**, na které lidé klikají **méně než na polovinu** obvyklé míry pro jejich pozici. Například stránka na 3. pozici má běžně CTR kolem 11 %. Pokud má jen 4 %, objeví se tady.

- **Očekávané CTR** je přibližný průměr podle veřejných studií. Berte ho orientačně, skutečné CTR ovlivňují i reklamy a další prvky stránky výsledků.
- **Ztracená kliknutí** odhadují, o kolik kliknutí stránka za období přišla. Podle nich je tabulka seřazená (nejvýše 50 stránek s aspoň 20 zobrazeními).

**Co s tím:** upravte **titulek** a **meta popis** stránky (v editoru obsahu v části SEO), aby výstižně popisovaly obsah a lákaly ke kliknutí.

Příležitosti nejsou k dispozici pro typy **Discover** a **Google Zprávy**, protože pro ně Google neuvádí dotazy ani pozice.

## 6. Srovnání období

Otevřete **Nástroje → Analytika → Google Search Console → Srovnání**, nebo záložku **Srovnání**. V poli **Srovnat s** vyberte:

- **Předchozím obdobím:** stejně dlouhé období těsně před vybraným (například posledních 28 dní proti 28 dnům před nimi). Hodí se pro rychlé zachycení poklesu.
- **Stejným obdobím před rokem:** odstraní vliv sezóny (Vánoce, prázdniny). Search Console uchovává data jen 16 měsíců, proto u delších období (například 365 dní) loňská data chybí. Stránka na to upozorní, zvolte pak kratší období. Se zapnutou funkcí **Google Search Console – historie metrik** (kapitola 14) se souhrnná čísla loňského období vezmou z uložené historie, pokud ji modul má za všechny dny (jen pro vyhledávání na webu a bez filtru značky). Tabulky dotazů a stránek ale zůstanou neúplné.

Srovnání používá jen úplná data, volba **Včetně čerstvých dat** se tu nenabízí. Typ vyhledávání a výběr značkových dotazů fungují stejně jako na přehledu.

**Karty nahoře** ukazují kliknutí, zobrazení, CTR a pozici aktuálního období, změnu (zeleně zlepšení, červeně zhoršení) a v závorce hodnotu srovnávaného období. Změna CTR je v procentních bodech (p. b.). U pozice je zlepšením pokles čísla.

**Tabulky** (vždy 20 řádků):

| Tabulka | Co ukazuje | Co s tím |
| --- | --- | --- |
| **Dotazy s největším poklesem** | dotazy, které přinesly nejvíc kliknutí méně | Zkontrolujte, zda stránka pro dotaz nespadla na horší pozici (sloupec Pozice, po najetí myší i dřívější hodnota), nebo zda nejde o sezónní výkyv. |
| **Dotazy s největším růstem** | dotazy, které přinesly nejvíc kliknutí navíc | Co funguje, rozviňte i na dalších stránkách. |
| **Nové dotazy** | dotazy, které ve srovnávaném období nebyly | Nová témata, o která je zájem. |
| **Ztracené dotazy** | dotazy, které v aktuálním období zmizely (hodnoty jsou ze srovnávaného období) | Smazaná nebo změněná stránka, ztráta pozic. |
| **Stránky s největším poklesem** / **růstem** | stránky podle změny kliknutí | Propad jedné stránky často znamená změnu jejího obsahu, adresy nebo konkurence. |

U typů **Discover** a **Google Zprávy** se srovnávají jen stránky, dotazy ani pozice tam nejsou.

U webů s velmi mnoha dotazy se srovnává jen 5 000 dotazů a stránek s nejvíce kliknutími. Stránka pak upozorní, že některé „nové“ a „ztracené“ položky mohly jen vypadnout ze srovnávaného seznamu.

## 7. Kanibalizace

Otevřete **Nástroje → Analytika → Google Search Console → Kanibalizace**, nebo záložku **Kanibalizace**.

O kanibalizaci jde, když se na jeden dotaz zobrazuje víc stránek vašeho webu a dělí se o zobrazení. Google pak neví, kterou stránku upřednostnit, a obvykle žádnou nezobrazí tak vysoko, jak by zobrazil jednu silnou stránku.

Tabulka ukazuje u každého dotazu jeho celkové kliknutí a zobrazení a pod ním stránky, které mají aspoň **10 %** jeho zobrazení. Sloupec **Podíl zobrazení** ukazuje, jak se o dotaz dělí. Seřazeno je podle toho, kolik zobrazení připadá na jiné stránky než tu nejsilnější. Zobrazí se nejvýše 50 dotazů s aspoň 20 zobrazeními.

**Co s tím:**

- Pokud stránky píšou o tom samém, **slučte je** do jedné a ze slabší nastavte přesměrování.
- Pokud má každá stránka jiný účel (například produkt a návod), **odlište je**: jiný titulek, nadpis a obsah zaměřený na jiný dotaz. Z obecné stránky odkažte na tu konkrétní.
- Ne každý řádek je problém. Domovská stránka a podstránka se na název firmy zobrazují běžně.

Odkazy na části stránky (`…#sekce`) se počítají jako stejná stránka.

## 8. Detail stránky a dotazu

Kliknutím na dotaz nebo stránku v kterékoli tabulce otevřete detail:

- **Detail stránky:** kliknutí, zobrazení, CTR a pozice stránky, graf vývoje a seznam **dotazů**, na které se stránka zobrazuje. Hodí se k tomu, abyste zjistili, co lidé na stránce hledají a zda tomu odpovídá titulek a obsah.
- **Detail dotazu:** totéž pro dotaz a seznam **stránek**, které se na něj zobrazují. Když jich je víc, podívejte se i na záložku Kanibalizace.

Detail ukazuje nejvýše 250 dotazů nebo stránek s nejvíce kliknutími. Z tabulky detailu se dá kliknutím pokračovat dál (ze stránky na dotaz a zpět). Období, typ vyhledávání, výběr dotazů a čerstvá data můžete na detailu měnit, detail zůstane na stejné stránce nebo dotazu. Adresa stránky nahoře otevře stránku na webu v novém okně.

U typů **Discover** a **Google Zprávy** ukazuje detail stránky jen souhrn a graf, detail dotazu není k dispozici.

## 9. Panel v editoru obsahu

Se zapnutou funkcí **Google Search Console – panel v editoru obsahu** uvidí redaktoři data Search Console přímo při úpravě stránky, bez přepínání do přehledu.

**Kde panel najdete:** v editoru stránek, které mají vlastní adresu na webu (část **Autoroute**, například stránky a články):

- když má typ obsahu část **SEO**, je panel v záložce **SEO** jako karta **Google Search Console**,
- jinak je panel dole pod ostatními částmi editoru.

U nové, ještě neuložené položky se panel nezobrazí. Data se načtou, až panel uvidíte na obrazovce (třeba po přepnutí na záložku SEO), takže otevření editoru nezdržuje.

**Co panel ukazuje** (za období z nastavení modulu, běžné vyhledávání na webu):

- **Kliknutí**, **Zobrazení**, **CTR** a **Pozici** stránky a pod každou hodnotou změnu proti předchozímu stejně dlouhému období (zeleně zlepšení, červeně zhoršení; u pozice je zlepšením pokles čísla),
- tip, když je stránka **na dosah první strany** (průměrná pozice 8 až 20) nebo má **nízké CTR vůči pozici** (pak pomůže lepší titulek a meta popis v téže záložce SEO),
- **Nejčastější dotazy**, na které se stránka zobrazuje (nejvýše 10),
- tlačítka **Detail stránky** a **Přehled Google Search Console**. Odkazy se otevírají v novém okně, rozpracované změny v editoru se tak neztratí.

Panel ukazuje data **publikované** verze stránky a její veřejné adresy. Data zahrnují všechny varianty adresy (s www i bez, s lomítkem na konci i bez); když jich Google zná víc, rozbalíte jejich seznam pod tabulkou. Domovská stránka má data pro kořen webu (/).

Když je zapnutý i **SEO audit** (kapitola 10), panel pod daty Search Console ukáže výsledek posledního vyhodnoceného auditu pro tuto stránku: skóre stránky a seznam nálezů se závažností (například chybějící meta popis nebo obrázky bez alternativního textu). Tlačítko **Detail v auditu** otevře podrobnosti v novém okně. Pokud audit stránku neprošel, sekce se nezobrazí.

Když je zapnutá i **indexace** (kapitola 11), panel ukáže sekci **Indexace v Googlu**: zda je stránka v indexu, stav podle Googlu, kdy ji Google naposledy procházel a kdy ji modul zkontroloval, a upozornění, když Google zvolil jinou kanonickou adresu. Tlačítko **Detail indexace** otevře podrobnosti v novém okně. Sekce chybí, dokud modul stránku nesleduje (nejpozději do hodiny po publikování).

Když je zapnutá i **rychlost stránek** (kapitola 12) a stránka je mezi měřenými stránkami, panel ukáže sekci **Rychlost stránek**: pro mobil i počítač skóre výkonu, hodnocení Core Web Vitals a hodnoty LCP, INP a CLS (bez dat skutečných návštěvníků laboratorní hodnoty s označením **laboratoř:**), kdy byla stránka změřena, a případnou chybu posledního měření. Tlačítko **Detail rychlosti** otevře podrobnosti v novém okně. U stránek, které se neměří, sekce chybí.

Panel vidí jen uživatelé s oprávněním **Zobrazit Google Search Console** (kapitola 17).

## 10. SEO audit webu

Se zapnutou funkcí **Google Search Console – SEO audit webu** projde web vlastní robot podobně jako robot vyhledávače. Projde stránky, zaznamená jejich stav a SEO údaje, vyhodnotí je a ukáže, co je potřeba opravit: nefunkční stránky a odkazy, přesměrování, chybějící nebo duplicitní titulky a popisy, nadpisy, obrázky bez popisu, chyby ve strukturovaných datech, osiřelé stránky a další. Výsledek shrne do skóre webu. Audit nepotřebuje připojení ke Google Search Console, prochází přímo váš web.

### Nastavení auditu

Otevřete **Nastavení → Integrace → Google Search Console**. Pod nastavením připojení je sekce **SEO audit webu**:

| Pole | Co zadat |
| --- | --- |
| **Výchozí adresa** | Odkud audit začne, obvykle úvodní stránka. Když pole necháte prázdné, použije se základní URL webu z obecného nastavení. Audit navštěvuje jen stránky stejného webu. |
| **Použít sitemapu** | Audit zkontroluje i adresy ze sitemapy. Doporučeno. |
| **Adresa sitemapy** | Nepovinné. Když je prázdné, použijí se sitemapy uvedené v robots.txt, případně `/sitemap.xml`. |
| **Následovat odkazy na stránkách** | Audit prochází odkazy z navštívených stránek. Bez toho zkontroluje jen výchozí adresu a sitemapu. |
| **Nejvýše stránek** | Kolik stránek audit nejvýše navštíví (10 až 5 000, výchozí 500). |
| **Nejvyšší hloubka prokliku** | Kolik kliknutí od výchozí stránky audit nejvýše jde (výchozí 10). |
| **Prodleva mezi požadavky (ms)** | Pauza mezi stránkami, aby audit web nezatěžoval (výchozí 500 ms). Pokud robots.txt žádá delší pauzu (Crawl-delay), použije se ta. |
| **Uchovávat běhů auditu** | Kolik posledních auditů se uchovává (výchozí 5). Starší se smažou i s výsledky. |
| **Spouštět automaticky** | **Jen ručně**, nebo každý den, týden, 2 týdny či 30 dní. |

Nastavení uložte tlačítkem **Uložit**. Tlačítko **Otevřít SEO audit** vede na stránku auditu.

### Spuštění auditu

1. Otevřete **Nástroje → Analytika → Google Search Console → SEO audit**.
2. Zkontrolujte výchozí adresu a limity v rámečku nahoře a klikněte na **Spustit audit**.
3. Audit běží na pozadí, stránku můžete opustit. Dokud běží, stránka ukazuje, kolik stránek už zpracoval a kolik jich čeká ve frontě, a obnovuje se sama.
4. Tlačítko **Zastavit audit** audit ukončí po dokončení aktuální stránky. Výsledky do té doby zůstanou zachované.

Najednou může běžet jen jeden audit. Audit se drží pravidel robots.txt webu (stránky zakázané pro všechny roboty nenavštíví, jen je označí) a představuje se jako robot **PVSeoAudit**, takže ho v robots.txt můžete omezit i samostatně.

### Výsledky

V tabulce **Běhy auditu** vidíte poslední audity: kdy začaly, stav (**Běží**, **Dokončeno**, **Zastaveno**, **Přerušeno**, **Selhalo**), počet stránek, chyb a blokovaných stránek, **skóre** webu a kdo audit spustil. Štítek **limit** znamená, že audit narazil na nastavený počet stránek a některé nalezené adresy nenavštívil. Odkaz **Výsledky** otevře podrobnosti.

Po skončení audit stránky sám **vyhodnotí**. Nahoře ve výsledcích uvidíte:

- **Skóre webu** od 0 do 100. Každá stránka začíná na 100 a za každý nález ztrácí body (chyba 25, varování 8, upozornění 2). Skóre webu je průměr všech stránek kromě stránek blokovaných v robots.txt. Čím víc, tím lépe; nad 90 je web v dobrém stavu.
- Počty nálezů podle závažnosti: **Chyby** (stránka nefunguje nebo jí vyhledávač nemůže zpracovat), **Varování** (problém, který zhoršuje výsledky ve vyhledávání) a **Upozornění** (doporučení nebo stav ke kontrole).

Výsledky mají dvě záložky.

**Nálezy** seskupují problémy podle oblasti (**Technické**, **Titulek a popis**, **Struktura obsahu**, **Strukturovaná data**, **Interní odkazy**). U každého nálezu je jeho závažnost, krátké vysvětlení, co s tím, a počet stránek. Kliknutím na název nálezu otevřete seznam dotčených stránek s podrobností (například délkou titulku nebo počtem nefunkčních odkazů) a související adresou (kde byl odkaz nalezen, kam vede přesměrování, která stránka má stejný titulek).

Co audit kontroluje:

| Oblast | Kontroly |
| --- | --- |
| **Technické** | nefunkční stránky (4xx, 5xx, nenačtené), nefunkční, řetězová a dočasná přesměrování, odkazy na nefunkční nebo přesměrované adresy, kanonická adresa (nefunkční nebo vedoucí jinam), stránky s **noindex**, sitemapa (stránky s noindex, nekanonické, nefunkční nebo blokované v robots.txt), smíšený obsah (HTTP na HTTPS stránce), odezva delší než 2 s, jazykové verze (hreflang) |
| **Titulek a popis** | chybějící, příliš dlouhý (titulek nad 60, popis nad 160 znaků), příliš krátký (titulek pod 30, popis pod 70 znaků), stejný na více stránkách |
| **Struktura obsahu** | chybějící nebo více nadpisů H1, přeskočená úroveň nadpisu, obrázky bez alternativního textu, méně než 200 slov, chybějící jazyk stránky |
| **Strukturovaná data** | neplatný JSON-LD, chybějící povinné a doporučené vlastnosti běžných typů (Product, Offer, Review, BreadcrumbList, FAQPage, Event, Recipe, JobPosting, VideoObject, LocalBusiness, Article, SoftwareApplication a další). U aplikací (SoftwareApplication) musí být vyplněné aspoň dvě z vlastností offers, aggregateRating, applicationCategory a operatingSystem. Nález pak vypadá např. `SoftwareApplication.(offers / aggregateRating / applicationCategory / operatingSystem) ≥ 2`. |
| **Interní odkazy** | osiřelé stránky (jen ve sitemapě, žádná stránka na ně neodkazuje), stránky víc než 3 kliknutí od výchozí stránky, stránky bez odkazů na zbytek webu |

Titulek, popis, struktura a interní odkazy se kontrolují jen u stránek, které mají být ve vyhledávání (načetly se, nemají noindex a jejich kanonická adresa je ta samá stránka).

**Adresy** ukazují všechny prošlé adresy. V poli **Zobrazit** vyberete, co chcete vidět:

| Volba | Co ukazuje | Co s tím |
| --- | --- | --- |
| **V pořádku (2xx)** | stránky, které se načetly | – |
| **Přesměrování (3xx)** | adresy, které přesměrovávají jinam; pod adresou je cíl a počet přesměrování v řetězci | Odkazy na webu změňte přímo na cílovou adresu. Řetězce přesměrování zkraťte na jedno. |
| **Nenalezeno a další chyby (4xx)** | nefunkční stránky (typicky 404) | Opravte nebo odeberte odkaz (stránku s odkazem uvidíte v detailu adresy jako **Nalezeno na**), případně nastavte přesměrování. |
| **Chyby serveru (5xx)** | stránky, na kterých web spadl | Předejte vývojáři, zkontrolujte logy webu. |
| **Nenačteno** | stránka neodpověděla včas nebo přesměrování bylo chybné | Zkontrolujte, zda je stránka dostupná. |
| **Blokováno v robots.txt** | adresy, které robots.txt zakazuje | Pokud má stránka být ve vyhledávání, upravte robots.txt. |
| **Jen v sitemapě** | adresy ze sitemapy, na které nevede žádný odkaz z prošlých stránek | Doplňte na stránku odkazy z jiných stránek webu, nebo ji ze sitemapy odeberte. |

Pole **Adresa obsahuje** vyhledá adresy podle části textu. Sloupec **Hloubka** ukazuje počet kliknutí od výchozí stránky, sloupec **Titulek** titulek stránky (**(chybí)** znamená, že stránka titulek nemá), sloupec **Nálezy** počty nálezů podle závažnosti (barevně) a **Skóre** skóre stránky.

Ze seznamu stránek u nálezu i z detailu adresy vede tlačítko **Upravit** (v detailu **Upravit položku obsahu**) přímo do editoru stránky v novém okně, takže chybu můžete hned opravit. Tlačítko se ukáže u stránek s vlastní adresou (Autoroute) a u domovské stránky; u jiných adres (například seznamy nebo stránky jiných modulů) chybí.

Kliknutím na adresu otevřete **Detail adresy**: všechny nálezy stránky s doporučením, odpověď serveru a přesměrování, odkud audit stránku našel a kolik prošlých stránek na ni odkazuje, titulek a popis s délkou, kanonickou adresu, robots, jazyk, nadpisy, obrázky, počet slov, odkazy, jazykové verze a strukturovaná data. Se zapnutou indexací (kapitola 11) je tu i karta **Indexace v Googlu** se stavem stránky v indexu a odkazem na detail indexace.

**Srovnání s minulým během:** od druhého vyhodnoceného auditu ukazují karty nahoře i změnu proti minulému běhu (zeleně zlepšení, červeně zhoršení). V tabulce nálezů přibude sloupec **Změna** se změnou počtu stránek (**nové** = nález v minulém běhu nebyl) a pod tabulkami seznam **Vyřešeno od minulého běhu**. Srovnání sleduje počty stránek u jednotlivých nálezů, ne konkrétní stránky.

**Export:** tlačítko **Exportovat nálezy (CSV)** na záložce Nálezy stáhne všechny nálezy (jeden řádek na nález stránky: adresa, stav, závažnost, oblast, nález, podrobnosti, související adresa, skóre stránky). Na stránce jednoho nálezu stáhne **Exportovat (CSV)** jen jeho stránky. Soubor se otevře v Excelu dvojklikem (oddělovač středník, česká diakritika).

**Vyhodnotit znovu:** tlačítko nad záložkami (jen s oprávněním *Spravovat*) použije aktuální pravidla na už uložené stránky, aniž by audit znovu procházel web. Hodí se u běhů z doby před aktualizací modulu (tam se jmenuje **Vyhodnotit výsledky**). Opravené stránky ale ukáže až nový audit.

## 11. Indexace

Se zapnutou funkcí **Google Search Console – indexace** se modul průběžně ptá Googlu, zda jsou publikované stránky webu v jeho indexu (stejně jako nástroj **Kontrola adresy URL** v Search Console). Uvidíte tak, které stránky Google zná a zobrazuje ve vyhledávání a proč ostatní ne. Funkce potřebuje funkční připojení k Search Console (kapitola 3) a zapnuté moduly **Contents** a **Autoroute**.

Sledují se všechny publikované stránky s vlastní adresou (část **Autoroute**, například stránky a články) a domovská stránka. Seznam se sám aktualizuje jednou za hodinu: nové stránky přibudou, nepublikované zmizí a u změněných stránek se zaznamená, že je potřeba je zkontrolovat znovu.

### Nastavení indexace

Otevřete **Nastavení → Integrace → Google Search Console**. Pod nastavením SEO auditu je sekce **Indexace**:

| Pole | Co zadat |
| --- | --- |
| **Kontrolovat stránky automaticky** | Stránky se kontrolují na pozadí bez vašeho zásahu. Bez zaškrtnutí se kontroluje jen tlačítkem **Zkontrolovat teď**. |
| **Kontrol za den** | Kolik stránek modul nejvýše zkontroluje za den (1 až 2 000, výchozí 500). Google dovoluje 2 000 kontrol denně na jednu property a tento limit sdílí všechny nástroje, které ho pro stejnou property používají. |
| **Znovu zkontrolovat po (dnech)** | Za kolik dní se už zkontrolovaná stránka zkontroluje znovu (výchozí 30). |
| **Povolit odesílání sitemap do Search Console** | Zobrazí na záložce **Sitemapy** tlačítka pro odeslání sitemapy Googlu. Servisní účet pak potřebuje v Search Console oprávnění **Úplné** (kapitola 2, krok 2). Bez zaškrtnutí modul Search Console jen čte. |

Nastavení uložte tlačítkem **Uložit**. Tlačítko **Otevřít indexaci** vede na přehled.

### Jak kontroly probíhají

- Jako první se kontrolují **nové** stránky (ještě nekontrolované nebo se změněnou adresou), potom **změněné** stránky (znovu publikované po poslední kontrole) a nakonec stránky, jejichž poslední kontrola je starší než nastavený počet dní.
- Denní limit se rozkládá do celého dne: každých 10 minut se zkontroluje jen malá část (u limitu 500 jsou to 4 stránky). Velký web se tak zkontroluje postupně za několik dní.
- Den kvóty se řídí časem Googlu (pacifický čas), v Česku se kvóta obnovuje kolem 9:00 ráno.
- Když Google ohlásí vyčerpanou kvótu, kontroly se do jejího obnovení zastaví.
- Stránka, jejíž kontrola selhala, se zkusí znovu za den.

### Přehled indexace

Otevřete **Nástroje → Analytika → Google Search Console → Indexace**. Stránka má dvě záložky: **Stránky** (tento přehled) a **Sitemapy** (viz níže).

Nahoře vidíte, kolik kontrol se dnes použilo a kdy se kvóta obnoví, zda kontroly běží automaticky, a kdy proběhla poslední synchronizace stránek a poslední kontroly. Uživatelé s oprávněním *Spravovat* tu mají tlačítka:

- **Zkontrolovat teď** aktualizuje seznam stránek a hned zkontroluje až 20 stránek z fronty (v rámci denního limitu, i při vypnuté automatické kontrole),
- **Synchronizovat stránky** jen aktualizuje seznam sledovaných stránek, nic nekontroluje,
- **Nastavení** otevře nastavení modulu.

Karty pod tím ukazují počty stránek: **Sledované stránky**, **V indexu**, **Mimo index**, **Zatím nezkontrolováno** a **Kontrola selhala**. Kliknutím na kartu se seznam vyfiltruje. Filtr najdete i v poli **Zobrazit**, pole **Stránka nebo adresa obsahuje** hledá podle názvu nebo adresy.

V seznamu stránek je u každé stránky:

- **název** (otevře **Detail indexace**, viz níže) a adresa,
- **stav**: **V indexu**, **Mimo index**, **Mimo index (chyba)**, **Zatím nezkontrolováno** nebo **Kontrola selhala**; štítek **změněno** nebo **nová adresa** znamená, že stránka čeká na novou kontrolu,
- **stav podle Googlu**, například *Odesláno a indexováno*, *Procházeno – momentálně neindexováno* nebo *Vyloučeno značkou noindex*,
- kdy stránku Google naposledy procházel a kdy ji modul zkontroloval,
- tlačítko **Search Console** otevře výsledek kontroly přímo v Search Console, tlačítko **Zkontrolovat** stránku hned zkontroluje znovu.

Co dělat s nejčastějšími stavy:

| Stav podle Googlu | Co to znamená a co s tím |
| --- | --- |
| **Odesláno a indexováno**, **Indexováno, neodesláno v sitemapě** | Stránka je v indexu. U druhého stavu ji doplňte do sitemapy. |
| **Objeveno – momentálně neindexováno** | Google o stránce ví, ale zatím ji neprocházel. U nové stránky počkejte, jinak na ni přidejte odkazy z jiných stránek webu. |
| **Procházeno – momentálně neindexováno** | Google stránku viděl, ale nezařadil ji. Obvykle pomůže obsáhlejší a užitečnější obsah a víc interních odkazů. |
| **Vyloučeno značkou noindex** | Stránka má zákaz indexace. Pokud má být ve vyhledávání, zákaz odeberte (v SEO nastavení stránky). |
| **Blokováno v robots.txt** | Google stránku nesmí procházet. Upravte robots.txt. |
| **Duplicitní…**, **Alternativní stránka se správnou kanonickou značkou** | Google považuje stránku za kopii jiné. Zkontrolujte kanonickou adresu a obsah stránky. |
| **Nenalezeno (404)**, **Soft 404**, **Chyba serveru (5xx)**, **Chyba přesměrování** | Google stránku nenačetl. Zkontrolujte, že stránka funguje (pomůže i SEO audit, kapitola 10). |
| **Google adresu nezná** | Google stránku zatím nenašel. Přidejte ji do sitemapy a odkažte na ni z jiných stránek. |

### Důvody podle Googlu

Karta **Důvody podle Googlu** seskupí zkontrolované stránky podle stavu, který ohlásil Google (například *Procházeno – momentálně neindexováno* nebo *Vyloučeno značkou noindex*). Stavy mimo index jsou nahoře, u každého je počet stránek. Kliknutím na stav se seznam vyfiltruje jen na tyto stránky; filtr zrušíte odkazem **Zrušit filtr důvodu**. Hodí se to pro hromadné opravy: všechny stránky se stejným důvodem mívají stejnou příčinu.

Po aktualizaci modulu se karta naplní po nejbližší synchronizaci stránek (do hodiny, nebo tlačítkem **Synchronizovat stránky**).

### Detail indexace

Kliknutím na název stránky v přehledu (nebo tlačítkem **Detail indexace** v panelu editoru či v SEO auditu) otevřete celý výsledek poslední kontroly:

- **Stav v Googlu:** stav a důvod, kdy proběhla kontrola, zda indexaci nebrání noindex (**Indexace povolena**), stav podle **robots.txt**, kdy Google stránku naposledy procházel, jakým robotem (**Chytrý telefon** nebo **Počítač**) a jak dopadlo **Stažení stránky** (například **Úspěšné**, **Nenalezeno (404)**, **Chyba serveru (5xx)**),
- **Kanonická adresa:** adresa uvedená na stránce a adresa, kterou zvolil Google. Když se liší, ukáže se upozornění: Google považuje stránku za kopii jiné adresy. Ověřte, že stránka není duplikátem a že interní odkazy i sitemapa vedou na adresu, kterou chcete mít ve vyhledávání,
- **Sitemapy**, ve kterých Google adresu našel,
- **Odkazující stránky**, které podle Googlu na stránku vedou (nejvýše 20),
- **Rozšířené výsledky** (například drobečková navigace nebo FAQ) s počtem položek, chyb a varování. Názvy typů a texty problémů posílá Google anglicky.

Tlačítka nahoře: **Upravit položku obsahu** (v novém okně), **Otevřít v Search Console** a **Zkontrolovat znovu** (jen s oprávněním *Spravovat*, při nastaveném připojení a nevyčerpaném denním limitu).

### Sitemapy

Sitemapa je seznam stránek webu pro vyhledávače. Google díky ní rychleji najde nové a změněné stránky. Záložka **Sitemapy** v přehledu indexace ukazuje výsledek poslední kontroly sitemap. Kontrolu spustíte tlačítkem **Zkontrolovat sitemapy** (oprávnění *Spravovat*). Se zapnutou automatickou kontrolou (**Kontrolovat stránky automaticky**) proběhne sama jednou denně. Kontrola sitemap nečerpá denní limit kontrol stránek.

- **Sitemapy v Search Console:** sitemapy odeslané Googlu. U každé uvidíte, kdy byla odeslána a kdy si ji Google naposledy stáhl, kolik adres obsahuje a kolik v ní Google našel chyb a varování. Štítek **čeká na Google** znamená, že ji Google ještě nezpracoval. Podrobnosti chyb najdete v Search Console (**Indexování → Soubory Sitemap**).
- **Sitemapy webu:** sitemapy, které modul na webu našel. Hledá je v souboru robots.txt (Orchard Core tam uvádí sitemapy modulu **Sitemaps**) a mezi sitemapami odeslanými v Search Console; když žádné nenajde, zkusí adresu `sitemap.xml`. U každé uvidíte výsledek stažení (počet adres, **HTTP 404**, **Nepodařilo se stáhnout**, **Prázdná nebo neplatná**). Sloupec **V Search Console** ukazuje, zda je sitemapa Googlu odeslaná. Štítek **neodesláno** znamená, že o ní Google možná neví.
- **Porovnání se sledovanými stránkami:** kolik publikovaných stránek **chybí ve sitemapách** a kolik adres je **jen ve sitemapách**.
  - Stránky, které ve sitemapách chybí, najde Google jen přes odkazy. Zkontrolujte nastavení sitemapy (například které typy obsahu do ní patří). Název stránky otevře detail indexace, tlačítko **Upravit** editor.
  - Adresy jen ve sitemapách mohou být stránky bez vlastní adresy (seznamy, stránky jiných modulů), nebo adresy smazaného či nepublikovaného obsahu, které do sitemapy nepatří.
  - Upozornění na adresy **s jiným hostem nebo schématem** (například `http` místo `https` nebo bez `www`) znamená chybu v nastavení webu: takové adresy Google ve sitemapě ignoruje.

**Odeslání sitemapy:** po zaškrtnutí **Povolit odesílání sitemap do Search Console** v nastavení přibude u neodeslané sitemapy webu tlačítko **Odeslat do Search Console** a u odeslaných sitemap **Odeslat znovu** (hodí se po větší změně webu). Google sitemapu zpracuje obvykle během několika dní. Bez povolení odešlete sitemapu přímo v Search Console (**Indexování → Soubory Sitemap → Přidat nový soubor Sitemap**).

### Co kontrola nedělá

Kontrola indexace nežádá o indexaci jednotlivých stránek a kromě výslovného odeslání sitemapy (viz výše) nic neodesílá Googlu, jen čte stav. O indexaci stránky můžete požádat ručně v Search Console (tlačítko **Search Console** u stránky, pak **Požádat o indexování**).

## 12. Rychlost stránek

Se zapnutou funkcí **Google Search Console – rychlost stránek** modul měří vybrané stránky službou Google **PageSpeed Insights**, stejně jako web [pagespeed.web.dev](https://pagespeed.web.dev/). Každá stránka se měří zvlášť pro mobil a pro počítač. Výsledek má dvě části:

- **Skuteční návštěvníci (Core Web Vitals):** jak rychle se stránka načítala uživatelům Chromu za posledních 28 dní. Právě tyto hodnoty Google používá jako jeden ze signálů pro řazení ve vyhledávání. Google je má jen u stránek s dostatečnou návštěvností. U méně navštěvovaných stránek ukáže aspoň hodnoty za celý web, u malých webů nemusí mít ani ty.
- **Laboratorní test (Lighthouse):** jednorázové načtení stránky na serverech Googlu se simulovaným telefonem nebo počítačem. Dává skóre **Výkon**, **Přístupnost**, **Osvědčené postupy** a **SEO** (0–100) a doporučení, co stránku zrychlí.

Funkce nepotřebuje připojení k Search Console, servisní účet ani ověřený web. Měřit lze jen stránky dostupné z internetu.

### Příprava: API klíč

Bez klíče Google povolí jen několik měření a ta často končí chybou vyčerpaného limitu. Klíč je zdarma:

1. V [Google Cloud Console](https://console.cloud.google.com/) otevřete projekt (může to být stejný projekt jako pro servisní účet).
2. V **APIs & Services → Library** vyhledejte **PageSpeed Insights API** a klikněte na **Enable**. Stejně zapněte i **Chrome UX Report API**: z něj modul načítá vývoj u skutečných návštěvníků za 25 týdnů. Bez něj měření funguje, jen chybí grafy vývoje.
3. V **APIs & Services → Credentials** klikněte na **Create credentials → API key** a klíč zkopírujte.
4. Doporučujeme klíč omezit: u klíče zvolte v **API restrictions** jen **PageSpeed Insights API** a **Chrome UX Report API**. Omezení podle webových stránek (HTTP referrer) nepoužívejte, měření běží ze serveru.

### Nastavení rychlosti stránek

Otevřete **Nastavení → Integrace → Google Search Console**. Pod nastavením indexace je sekce **Rychlost stránek**:

| Pole | Co zadat |
| --- | --- |
| **API klíč pro PageSpeed Insights** | Klíč z předchozího kroku. Ukládá se šifrovaně a po uložení se už nezobrazuje. Když necháte pole prázdné, uložený klíč zůstane. Zaškrtnutím **Odebrat uložený klíč** ho smažete. |
| **Měřené stránky** | Jedna stránka na řádek: adresa, nebo `Název \| adresa` (například `Článek \| /blog/muj-clanek`). Cesta začínající `/` se připojí k základní adrese webu. Nejvýše 20 stránek. Když pole necháte prázdné, měří se jen úvodní stránka. |
| **Měřit automaticky** | **Jen ručně**, **Každý den**, **Každý týden** (výchozí), **Každé 2 týdny** nebo **Každých 30 dní**. |
| **Uchovávat výsledky (dny)** | Jak dlouho se drží historie měření (30 až 730 dní, výchozí 400). Starší výsledky se mažou. |

**Které stránky vybrat:** stránky postavené ze stejné šablony (například všechny články) mívají podobnou rychlost. Stačí proto vybrat jednu typickou stránku z každé šablony: úvodní stránku, článek, produkt, výpis článků nebo produktů, kontakt. Měřit všechny stránky webu nemá smysl.

Nastavení uložte tlačítkem **Uložit**. Tlačítko **Otevřít rychlost stránek** vede na přehled.

### Přehled rychlosti

Přehled otevřete v **Nástroje → Analytika → Google Search Console → Rychlost stránek**.

- Záložky **Přehled** a **Srovnání stránek** (viz níže).
- Nahoře je stav posledního měření (kdy proběhlo, kolik měření se povedlo a kolik selhalo) a termín dalšího automatického měření.
- Tlačítko **Změřit teď** spustí měření hned (oprávnění *Spravovat*). Jedna stránka trvá asi půl minuty, 5 stránek na mobilu i počítači tedy asi 5 minut. Průběh se ukazuje na stránce, můžete ji ale zavřít, měření doběhne samo. Tlačítko **Zastavit** měření ukončí po aktuální stránce.
- Po měření stránek modul načte i vývoj u skutečných návštěvníků (Chrome UX Report). Google ho aktualizuje jednou týdně, proto se znovu načítá nejvýše jednou za 3 dny. Když se nenačte (například není zapnuté Chrome UX Report API), ukáže se žlutá hláška **Historie skutečných návštěvníků se nenačetla** s důvodem.
- Tabulka ukazuje pro každou stránku sloupec **Mobil** a **Počítač**:
  - barevné skóre výkonu z laboratorního testu: **90–100** zelené (dobré), **50–89** oranžové (potřebuje zlepšit), **pod 50** červené (špatné);
  - **CWV** s celkovým hodnocením Core Web Vitals skutečných návštěvníků (**Dobré**, **Potřebuje zlepšit**, **Špatné**) a hodnoty LCP, INP a CLS;
  - když Google nemá data návštěvníků, je místo nich označení **laboratoř:** a hodnoty LCP, TBT a CLS z testu;
  - odkaz **Detail**.

Co znamenají zkratky:

| Metrika | Co měří | Dobré |
| --- | --- | --- |
| **LCP** – vykreslení největšího obsahu | kdy se zobrazí hlavní obsah stránky (velký obrázek nebo blok textu) | do 2,5 s |
| **INP** – odezva na interakci | jak rychle stránka zareaguje na kliknutí nebo psaní (jen skuteční návštěvníci) | do 200 ms |
| **CLS** – kumulativní posun rozvržení | jak moc obsah při načítání poskakuje | do 0,1 |
| **TBT** – celková doba blokování | jak dlouho je stránka v testu zaneprázdněná skripty a nereaguje (laboratorní náhrada INP) | do 200 ms |
| **FCP** – první vykreslení obsahu | kdy se zobrazí první text nebo obrázek | do 1,8 s |
| **TTFB** – doba do prvního bajtu | jak rychle odpoví server | do 0,8 s |

### Detail stránky

Odkaz **Detail** otevře podrobnosti jedné stránky. Záložky **Mobil** a **Počítač** přepínají zařízení.

- **Laboratorní test (Lighthouse):** čtyři skóre a hodnoty LCP, CLS, TBT, FCP a Index rychlosti. Když stránka přesměrovala na jinou adresu, je tu upozornění.
- **Skuteční návštěvníci (Core Web Vitals):** hodnoty za **tuto stránku** a za **celý web**. Jde o 75. percentil: tři čtvrtiny návštěv byly stejně rychlé nebo rychlejší.
- **Vývoj u skutečných návštěvníků (25 týdnů):** grafy LCP, INP a CLS za posledních 25 týdnů pro tuto stránku (modře) a celý web (šedě). Zelená a červená přerušovaná čára jsou hranice dobré a špatné hodnoty. Každý bod shrnuje 28 dní, změny na webu se proto v grafu projeví postupně během několika týdnů. Grafy potřebují API klíč se zapnutým Chrome UX Report API. U stránky s malou návštěvností ukáže Google jen celý web.
- **Příležitosti ke zrychlení:** doporučení z testu (například zmenšit obrázky nebo odložit skripty) s odhadovanou úsporou času. Texty doporučení jsou v jazyce webu, který dodává Google.
- **Vývoj laboratorních skóre:** graf čtyř skóre z posledních úspěšných měření (od dvou měření).
- **Historie měření:** výsledky posledních měření včetně neúspěšných.

Laboratorní skóre se mezi jednotlivými měřeními liší o několik bodů, i když se na webu nic nezměnilo. Sledujte spíš vývoj než jednu hodnotu. Data skutečných návštěvníků se po úpravě webu mění postupně, protože zahrnují posledních 28 dní.

### Srovnání stránek

Záložka **Srovnání stránek** ukazuje všechny měřené stránky vedle sebe. Tlačítka **Mobil** a **Počítač** přepínají zařízení.

- **Skóre výkonu Lighthouse:** sloupcový graf se skóre každé stránky, barva odpovídá hodnocení (zelená, oranžová, červená).
- **Metriky:** tabulka se skóre výkonu a SEO, LCP, INP, CLS, TBT a hodnocením Core Web Vitals. LCP a CLS jsou od skutečných návštěvníků. Hodnota s hvězdičkou je z laboratorního testu, protože Google pro stránku nemá dost dat. Název stránky otevře detail.
- **Společné příležitosti:** doporučení, která se objevila aspoň na dvou stránkách, s počtem a názvy stránek a největší odhadovanou úsporou. Taková doporučení obvykle souvisejí s částí, kterou mají stránky společnou (hlavička, písma, skripty, styly šablony). Jedna oprava pak zrychlí všechny tyto stránky.

Když je jedna šablona výrazně pomalejší než ostatní, začněte jejím detailem a doporučeními v něm.

## 13. SEO úkoly

Se zapnutou funkcí **Google Search Console – SEO úkoly** modul spojí problémy ze SEO auditu (kapitola 10), indexace (kapitola 11) a rychlosti stránek (kapitola 12) do jednoho seznamu úkolů. Seznam najdete v **Nástroje → Analytika → Google Search Console → SEO úkoly**.

Úkoly berou jen z funkcí, které máte zapnuté. Bez žádné z nich zůstane seznam prázdný.

### Co je úkol

Úkol je jeden problém na jedné stránce, například „Chybí meta popis“ na stránce Kontakt nebo „Stránka není v indexu Googlu“. Úkoly vznikají takto:

- **SEO audit:** každý nález posledního vyhodnoceného auditu.
- **Indexace:** stránka, kterou Google nemá v indexu (varování), a stránka, kterou se nepodařilo zkontrolovat (upozornění).
- **Rychlost stránek:** stránka se špatnými Core Web Vitals u skutečných návštěvníků (chyba) nebo s hodnotami, které potřebují zlepšit (varování). Když Google nemá data návštěvníků, rozhoduje skóre výkonu z laboratorního testu: pod 50 je varování, 50–89 upozornění. Mobil a počítač jsou samostatné úkoly.

### Řazení podle dopadu

Úkoly jsou seřazené podle **dopadu**: závažnost problému (chyba, varování, upozornění) násobená návštěvností stránky z vyhledávání za posledních 28 dní. Chyba na stránce, kterou lidé ve vyhledávání vidí tisíckrát měsíčně, je proto výš než stejná chyba na stránce, kterou nikdo nenajde. Sloupec **Kliknutí / zobrazení** ukazuje návštěvnost, ze které se dopad počítá.

Návštěvnost se bere ze Search Console. Když modul není připojený k Search Console, úkoly jsou seřazené jen podle závažnosti.

### SEO skóre

Karta **SEO skóre** nahoře ukazuje jedno číslo 0–100 za celý web. Skládá se ze tří částí:

- **SEO audit** (váha 40 %): skóre posledního vyhodnoceného auditu,
- **Stránky v indexu Googlu** (váha 30 %): podíl zkontrolovaných stránek, které Google má v indexu,
- **Rychlost stránek** (váha 30 %): průměr měřených stránek. Dobré Core Web Vitals znamenají 100 bodů, „potřebuje zlepšit“ 50 a špatné 0. Bez dat návštěvníků se použije laboratorní skóre výkonu.

Když některá část chybí (funkce je vypnutá nebo zatím nemá data), skóre se spočítá ze zbývajících částí. Skóre 90–100 je dobré, 50–89 potřebuje zlepšit, pod 50 je špatné. Graf **Vývoj SEO skóre** ukazuje jednu hodnotu za den za posledních 180 dní.

### Přepočet

Úkoly a skóre se přepočítávají automaticky každých 6 hodin. Tlačítko **Přepočítat teď** je přepočítá hned, třeba po novém auditu nebo měření rychlosti.

Při přepočtu modul porovná úkoly s aktuálními výsledky kontrol:

- nový problém se přidá jako otevřený úkol,
- otevřený úkol, jehož problém už kontrola nenašla, se označí jako **vyřešený automaticky**,
- vyřešený úkol, jehož problém se znovu objevil, se znovu otevře. Když jste ho označili jako vyřešený ručně, dostane štítek **znovu otevřeno**.

Přepočet jen sbírá výsledky. Sám nespouští audit, kontrolu indexace ani měření rychlosti. Opravený problém proto zmizí až po dalším auditu, kontrole nebo měření a následném přepočtu.

### Práce s úkoly

Nad seznamem jsou počty otevřených úkolů podle závažnosti a zdroje. Kliknutím na počet se seznam vyfiltruje. Filtr umí i stav (**Otevřené**, **Vyřešeno**, **Ignorováno**, **Vše**), zdroj, závažnost a hledání v názvu nebo adrese stránky.

U každého úkolu je popis problému, doporučení a tlačítka:

- **Detail** otevře detail v auditu, indexaci nebo rychlosti stránek,
- **Vyřešeno** označí úkol jako vyřešený. Při dalším přepočtu se ověří; pokud problém trvá, úkol se znovu otevře,
- **Ignorovat** úkol skryje ze seznamu otevřených úkolů a přepočet ho už nemění. Hodí se pro záměrné stavy, například `noindex` na stránce, která ve vyhledávání být nemá,
- **Znovu otevřít** vrátí vyřešený nebo ignorovaný úkol mezi otevřené.

Vyřešené úkoly, jejichž problém se 180 dní neobjevil, se smažou.

### Export do CSV

Tlačítko **Export CSV** vpravo vedle filtru stáhne úkoly podle aktuálního filtru jako soubor pro Excel: závažnost, zdroj, problém, podrobnosti, doporučení, stránku a adresu, kliknutí a zobrazení, dopad, stav, datum zjištění a vyřešení a kdo stav změnil. Hodí se například pro předání úkolů kodérovi nebo copywriterovi.

### Týdenní e-mail

Modul umí jednou týdně poslat e-mail se souhrnem:

- SEO skóre, jeho složky a změna proti minulému týdnu,
- počty otevřených úkolů a nové problémy za posledních 7 dní,
- nejdůležitější otevřené úkoly,
- návštěvnost z vyhledávání za posledních 7 dní proti předchozím 7 dnům a stránky s největším poklesem kliknutí (jen s připojenou Search Console),
- odkaz na SEO úkoly v administraci (jen s vyplněnou základní URL webu v **Nastavení → Obecné**).

E-mail odesílá OrchardCore, proto musí být zapnutá funkce **Email** (**Konfigurace → Funkce**) a v **Nastavení → E-mail** nastavený způsob odesílání (například SMTP).

Nastavení je v **Nastavení → Integrace → Google Search Console**, v sekci **SEO úkoly**:

- **Posílat týdenní e-mail se SEO souhrnem:** zapne pravidelné odesílání.
- **Příjemci:** e-mailové adresy oddělené čárkou, středníkem nebo novým řádkem, nejvýše 20.
- **Den odeslání:** e-mail přijde ve zvolený den po 7:00 v časovém pásmu webu. Těsně před odesláním se úkoly přepočítají.

Tlačítko **Odeslat souhrn e-mailem** na stránce SEO úkolů pošle souhrn hned, i když je pravidelné odesílání vypnuté. Hodí se k vyzkoušení. Pod tlačítky je vidět, kdy se e-mail naposledy odeslal, a případná chyba posledního odeslání.

## 14. Historie vyhledávání

Search Console uchovává data jen 16 měsíců. Starší čísla už od Googlu nezískáte, takže bez vlastní historie nejde porovnat například letošní rok s předloňským.

Se zapnutou funkcí **Google Search Console – historie metrik** modul ukládá denní souhrn webu (kliknutí, zobrazení a průměrnou pozici ve vyhledávání na webu) do databáze natrvalo. Historii najdete v **Nástroje → Analytika → Google Search Console → Historie**.

### Jak se historie plní

- První aktualizace načte posledních 16 měsíců, tedy vše, co Google ještě má. Proto funkci zapněte co nejdřív: historie se prodlužuje až od zapnutí.
- Spolu s denními daty se uloží i měsíční snímky stránek a dotazů (viz níže) za každý ukončený měsíc posledních 16 měsíců.
- Potom se historie aktualizuje automaticky jednou denně a doplní nové dny. Posledních 7 dní se načte znovu, protože je Google ještě může upravit.
- Tlačítko **Aktualizovat teď** aktualizaci spustí hned.
- Data jsou vždy o 3 dny starší než dnešek, stejně jako v přehledu (kapitola 4).
- Když v nastavení změníte property, historie nové property se ukládá zvlášť. Historie původní property v databázi zůstane a ukáže se znovu, když se k ní vrátíte.

### Co stránka ukazuje

- **Po letech:** kliknutí, zobrazení, CTR a pozice za každý rok a změna proti předchozímu roku.
- **Kliknutí po měsících** a **Zobrazení po měsících:** grafy za celou uloženou historii.
- **Po měsících:** tabulka měsíců od nejnovějšího se změnou proti stejnému měsíci o rok dříve (**Meziročně**).

Hvězdička u roku nebo měsíce znamená, že období nemá data za všechny dny (první uložený nebo aktuální rok či měsíc). Takové hodnoty porovnávejte opatrně.

### Stránky a dotazy po měsících

Za každý ukončený měsíc modul uloží 500 stránek a 500 dotazů s nejvíce kliknutími. Ve spodní části stránky Historie můžete porovnat libovolné dva uložené měsíce, i starší než 16 měsíců:

1. Záložkami **Stránky** a **Dotazy** zvolte, co porovnávat.
2. Vyberte **Měsíc** a **Srovnat s**. Výchozí je poslední uložený měsíc a stejný měsíc o rok dříve (pokud ještě není uložený, předchozí měsíc).
3. Klikněte na **Použít**.

Tabulka ukazuje 50 stránek nebo dotazů s nejvíce kliknutími v hlavním měsíci, kliknutí v obou měsících a změnu. Štítek **nové** znamená, že položka ve srovnávaném měsíci mezi uloženými nebyla, štítek **vypadlo**, že chybí v hlavním měsíci. U velkých webů to může znamenat i to, že položka byla těsně pod limitem 500.

Snímek aktuálního měsíce se uloží až po jeho skončení (data jsou o 3 dny zpožděná).

## 15. Widgety na úvodní stránce administrace

Se zapnutou funkcí **Google Search Console – widgety dashboardu** můžete data zobrazit i na úvodní stránce administrace (Admin Dashboard).

1. Na úvodní stránce administrace přejděte do režimu úprav dashboardu a klikněte na **Přidat widget**.
2. Vyberte **Google Search Console**.
3. Zvolte **Zobrazovaná data**:
   - **Výkon ve vyhledávání** (kliknutí, zobrazení, CTR, pozice),
   - **Nejčastější vyhledávací dotazy**,
   - **Nejlepší stránky ve vyhledávání**,
   - **Vyhledávání podle zemí**,
   - **Vyhledávání podle zařízení**,
   - **Rychlost stránek** (jen se zapnutou funkcí **Google Search Console – rychlost stránek**): měřené stránky se skóre výkonu pro mobil a počítač a barevnou tečkou s hodnocením Core Web Vitals skutečných návštěvníků. Nepotřebuje připojení k Search Console.
   - **SEO skóre a úkoly** (jen se zapnutou funkcí **Google Search Console – SEO úkoly**): souhrnné SEO skóre a jeho složky, počty otevřených chyb, varování a upozornění a pět úkolů s největším dopadem (kapitola 13). Nepotřebuje připojení k Search Console.
4. Zvolte **Období**: **Podle nastavení modulu**, nebo posledních 7, 28, 90, 180 či 365 dní. Rychlost stránek a SEO úkoly období nepoužívají, ukazují poslední měření, resp. přepočet. Widget uložte.

Widget můžete přidat víckrát, například jeden s výkonem a druhý s nejčastějšími dotazy. Velikost a pořadí widgetů nastavíte v režimu úprav dashboardu. Štítek vpravo nahoře ukazuje délku období (po najetí myší i přesná data). Tlačítko **Přehled Google Search Console** otevře celý přehled se stejným obdobím, u widgetu rychlosti tlačítko **Rychlost stránek** její přehled a u widgetu SEO úkolů tlačítko **SEO úkoly** jejich seznam.

Když widget místo dat ukazuje hlášku, popisuje příčinu: nenakonfigurovaný modul nebo chybu spojení (kapitola 18). Uživatelé, kteří smí modul spravovat, u hlášky uvidí i odkaz **Nastavení**.

## 16. Bezpečnost klíče

- Klíč servisního účtu je v databázi webu uložený šifrovaně a v administraci se nikdy nezobrazuje.
- Servisní účet potřebuje v Search Console jen oprávnění ke čtení (**Omezené**). Oprávnění **Úplné** mu dejte, jen pokud chcete z modulu odesílat sitemapy. Nedávejte mu roli Vlastník.
- Šifrovací klíče jsou uložené u webu (ve složce `App_Data`). Když se web přesune na jiný server bez této složky, nebo se nastavení přenese na jiný web, klíč nepůjde přečíst a přehled se bude chovat jako nenakonfigurovaný. Stačí v nastavení vložit klíč znovu.
- API klíč pro PageSpeed Insights je také uložený šifrovaně a v administraci se nezobrazuje. Když unikne, smažte ho v Google Cloud Console, vytvořte nový a vložte ho do nastavení.
- Když klíč někdo mohl vidět (třeba ležel ve sdílené složce), vytvořte v Google Cloud Console u servisního účtu nový klíč, vložte ho do nastavení a starý klíč v Google Cloud Console smažte.

## 17. Kdo smí modul používat

Role **Administrator** má přístup automaticky. Jiné roli oprávnění přidělíte v **Řízení přístupu → Role**:

| Oprávnění | Co povoluje |
| --- | --- |
| **Zobrazit Google Search Console** | přehled, příležitosti, srovnání, kanibalizace, detail, widgety na úvodní stránce, panel v editoru obsahu, výsledky SEO auditu, přehled a detail indexace, sitemapy, přehled a detail rychlosti stránek, SEO úkoly a skóre, export úkolů do CSV, historie vyhledávání |
| **Spravovat Google Search Console** | nastavení modulu, test připojení, spuštění, zastavení a nové vyhodnocení SEO auditu, ruční kontrola a synchronizace indexace, kontrola a odeslání sitemap, spuštění a zastavení měření rychlosti, přepočet SEO úkolů, změna jejich stavu a ruční odeslání souhrnu, aktualizace historie; zahrnuje i zobrazení přehledu a widgetů |

Stránku nastavení navíc hlídá OrchardCore: pokud se roli s oprávněním *Spravovat* neotevře, přidejte jí také oprávnění ke správě nastavení webu. Pro widgety na úvodní stránce potřebuje role přístup k úvodní stránce administrace a oprávnění zobrazit obsah typu **Google Search Console**.

## 18. Časté problémy

| Hláška nebo problém | Řešení |
| --- | --- |
| **Google Search Console není nakonfigurována** | Modul není zapnutý, nebo chybí property či klíč. Doplňte nastavení (kapitola 3). |
| **Účet služby nemá přístup k této property ve Search Console, nebo property neexistuje** | E-mail servisního účtu není v Search Console přidaný (kapitola 2, krok 2), nebo adresa property neodpovídá přesně (`www`, `https`, doména vs. předpona URL – kapitola 2, krok 3). |
| **V projektu Google Cloud … není povolené Google Search Console API** | V Google Cloud Console v projektu servisního účtu povolte Google Search Console API (kapitola 2, krok 1, bod 2). Projevení může trvat několik minut. |
| **Klíč účtu služby je neplatný, zrušený nebo ho nelze načíst** | Klíč byl v Google Cloud Console smazán, nebo vložený obsah není celý. Vytvořte nový klíč a vložte celý obsah souboru. |
| **JSON není klíč účtu služby** | Vložili jste jiný soubor (třeba přihlašovací údaje OAuth klienta). Klíč musí obsahovat `"type": "service_account"`. |
| **V klíči účtu služby chybí client_email nebo private_key** / **není platný JSON** | Obsah souboru se nezkopíroval celý. Otevřete soubor znovu a zkopírujte vše od první `{` po poslední `}`. |
| **Zadejte property jako předponu URL … nebo doménu …** | Adresa není ve správném tvaru. Použijte `https://www.example.cz/` nebo `sc-domain:example.cz`. |
| **Kvóta Google Search Console API je vyčerpaná** | Google omezuje počet dotazů. Počkejte a zkuste to později. |
| **Google Search Console je dočasně nedostupná** | Výpadek na straně Googlu nebo sítě. Zkuste to později. |
| Přehled ukazuje nuly | Web se ve zvoleném období ve vyhledávání nezobrazoval, nebo je property nová a Google pro ni zatím nemá data (sběr začíná ověřením webu v Search Console). |
| Čísla se liší od Search Console | Přehled končí 3 dny před dneškem a data si pamatuje hodinu (kapitola 4). Porovnávejte stejné období. Drobné rozdíly v CTR a pozici mohou vznikat zaokrouhlením. |
| Srovnání ukazuje velký propad a upozornění na 16 měsíců | Srovnávané období je starší, než Search Console uchovává data. Zvolte kratší období (kapitola 6), nebo zapněte historii metrik (kapitola 14): jakmile pokryje celé srovnávané období, souhrnná čísla se vezmou z ní. |
| Na stránce Historie chybí srovnání stránek a dotazů | Snímky se ukládají jen za ukončené měsíce při aktualizaci historie. Klikněte na **Aktualizovat teď**. |
| **Regulární výraz značky …** (chyba v nastavení) | Výraz obsahuje chybu nebo konstrukci, kterou Search Console nepodporuje (například `(?=`). Použijte jednoduché varianty oddělené `\|`. |
| Výběr **Dotazy** se nezobrazuje | V nastavení není vyplněné pole **Značkové dotazy** (kapitola 3). |
| Kanibalizace je prázdná | Žádný dotaz nemá aspoň dvě stránky s 10 % zobrazení, nebo je období krátké. Zkuste delší období. |
| Příležitosti jsou prázdné | Web má za zvolené období málo zobrazení (dotaz nebo stránka potřebuje aspoň 20), nebo žádné dotazy ani stránky nesplňují podmínky. Zkuste delší období, například 90 dní. |
| Panel v editoru obsahu se nezobrazuje | Není zapnutá funkce **Google Search Console – panel v editoru obsahu**, modul není nakonfigurovaný, typ obsahu nemá část Autoroute, položka ještě není uložená, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| Panel píše, že položka není publikovaná | Google zná jen publikované stránky. Po publikování se data objeví, až Google stránku najde (obvykle za několik dní až týdnů). |
| Panel nemá žádná data, i když stránka ve vyhledávání je | Zkontrolujte, že property v nastavení odpovídá adrese webu (kapitola 3). Po změně adresy stránky Google zná zatím jen starou adresu, data pro novou přibudou postupně. |
| Názvy zemí jsou anglicky | Prohlížeč má vypnutý JavaScript nebo je velmi starý. České názvy doplňuje prohlížeč. |
| Po přesunu webu přehled přestal fungovat | Klíč nejde dešifrovat (kapitola 16). Vložte klíč znovu. |
| Položka **SEO audit** v menu chybí | Není zapnutá funkce **Google Search Console – SEO audit webu**, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| **Výchozí adresa není nastavená** | V nastavení auditu vyplňte **Výchozí adresu**, nebo v **Nastavení → Obecné** základní URL webu (kapitola 10). |
| Tlačítko **Spustit audit** chybí | Audit může spouštět jen uživatel s oprávněním **Spravovat Google Search Console**. |
| Audit našel jen jednu nebo pár stránek | Výchozí stránka nemá odkazy na stejný web (např. přesměrovává na jinou doménu), je zakázaná v robots.txt, nebo je vypnuté **Následovat odkazy**. Zkontrolujte výsledek výchozí adresy. |
| Běh má stav **Přerušeno** | Web se během auditu restartoval. Spusťte audit znovu. |
| Běh má stav **Selhalo** | Audit se nemohl dokončit kvůli neočekávané chybě (podrobnosti jsou v logu webu). Zkontrolujte výchozí adresu a dostupnost webu. |
| Výsledky píšou **Výsledky zatím nejsou vyhodnocené** | Běh proběhl před aktualizací modulu, nebo se vyhodnocení nepovedlo (podrobnosti v logu webu). Klikněte na **Vyhodnotit výsledky**. |
| Nález se mi nezdá (například délka titulku) | Pravidla jsou orientační: Google zkracuje titulky podle šířky textu, ne podle počtu znaků, a ne každý nález je chyba (třeba záměrný noindex nebo canonical na jinou stránku). Posuďte nález podle vysvětlení u něj. |
| U stránky chybí tlačítko **Upravit** | Stránka nemá vlastní adresu z Autoroute (je to třeba seznam, výsledek hledání nebo stránka jiného modulu), adresa se od auditu změnila, nebo audit procházel jinou doménu než tento web. |
| Panel v editoru nemá sekci SEO audit | Funkce SEO audit není zapnutá, žádný audit ještě není vyhodnocený, nebo audit stránku neprošel (limit stránek, žádný odkaz ani záznam ve sitemapě). |
| Ve výsledcích je mnoho stránek **Nenačteno** | Web odpovídá pomalu nebo je přetížený. Zvyšte **Prodlevu mezi požadavky**. |
| Položka **Indexace** v menu chybí | Není zapnutá funkce **Google Search Console – indexace**, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| Indexace nesleduje žádné stránky | Seznam se plní při synchronizaci (jednou za hodinu, nebo tlačítkem **Synchronizovat stránky**). Sledují se jen publikované stránky s adresou z Autoroute a domovská stránka. |
| Panel v editoru nebo detail adresy v auditu nemá sekci **Indexace v Googlu** | Funkce indexace není zapnutá, nebo modul stránku zatím nesleduje (synchronizace probíhá jednou za hodinu). U adresy v auditu se sekce ukáže jen pro stránky s vlastní adresou (Autoroute) a domovskou stránku. |
| Na záložce **Sitemapy** jsou sitemapy webu **Nepodařilo se stáhnout** | Web se nedokáže připojit sám k sobě na veřejné adrese (např. za proxy nebo na vývojovém počítači). Ověřte, že adresa sitemapy jde otevřít ze serveru webu. |
| Sitemapy webu mají **HTTP 404** u `sitemap.xml` | Web nemá sitemapu na výchozí adrese a robots.txt žádnou neuvádí. Zapněte modul **Sitemaps** a sitemapu vytvořte (**Konfigurace → SEO → Sitemaps**), případně ji uveďte v robots.txt. |
| Odeslání sitemapy skončí hláškou **Google sitemapu odmítl** | Servisní účet nemá v Search Console oprávnění **Úplné** (kapitola 2, krok 2), nebo sitemapa leží mimo property. |
| Karta **Důvody podle Googlu** chybí | Žádná stránka zatím nemá výsledek kontroly, nebo po aktualizaci modulu ještě neproběhla synchronizace stránek. |
| **Adresy stránek nejde sestavit: property v Search Console je typu doména…** | U property typu doména (`sc-domain:`) musí být v **Nastavení → Obecné** vyplněná základní URL webu, jinak modul neví, na jaké adrese stránky jsou. |
| Stránky zůstávají **Zatím nezkontrolováno** | Automatická kontrola je vypnutá, denní limit je vyčerpaný, nebo se kontroly zastavily kvůli chybě (červená hláška nahoře v přehledu). Velký web se kontroluje postupně několik dní. |
| Kontrola stránky selhala: **Google adresu nezkontroloval** | Adresa stránky nepatří do property v Search Console (např. jiná doména nebo `www`). Zkontrolujte property (kapitola 2, krok 3) a základní URL webu. |
| Stav podle Googlu je anglicky | Google vrátil stav, který modul zatím nezná. Význam najdete v nápovědě Search Console. |
| Položka **Rychlost stránek** v menu chybí | Není zapnutá funkce **Google Search Console – rychlost stránek**, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| **Není co měřit** | V nastavení rychlosti nejsou zadané stránky a není nastavená základní adresa webu (**Nastavení → Obecné**). Zadejte stránky úplnými adresami (kapitola 12). |
| **API klíč pro PageSpeed Insights je neplatný nebo omezený** | Klíč byl smazán nebo má omezení, které měření nepovolí (například omezení podle HTTP referreru). Zkontrolujte klíč v Google Cloud Console (kapitola 12). |
| **V projektu Google Cloud, ke kterému klíč patří, není zapnuté PageSpeed Insights API** | V projektu klíče zapněte PageSpeed Insights API (kapitola 12, krok 2). |
| **Byl vyčerpán limit PageSpeed Insights API** | Bez klíče je limit velmi nízký, zadejte API klíč. S klíčem zkuste měření později. |
| **Lighthouse stránku nedokázal změřit** | Stránka není dostupná z internetu (například web na vývojovém počítači nebo za heslem), vrací chybu, nebo se nevykreslila včas. Ověřte adresu na [pagespeed.web.dev](https://pagespeed.web.dev/). |
| **Historie skutečných návštěvníků se nenačetla: … není zapnuté Chrome UX Report API** | V projektu API klíče zapněte Chrome UX Report API a pokud má klíč omezení API, povolte ho i tam (kapitola 12). Historie se načte při příštím měření. |
| Detail píše **Historie se načte při příštím měření** | Historie se načítá po měření stránek. Klikněte na **Změřit teď**, nebo počkejte na automatické měření. |
| Panel v editoru neukazuje sekci **Rychlost stránek** | Stránka není mezi měřenými stránkami v nastavení rychlosti (kapitola 12), nebo funkce **Google Search Console – rychlost stránek** není zapnutá. Adresa v nastavení musí odpovídat adrese stránky (na `https`, `www` a lomítku na konci nezáleží). |
| Widget **Rychlost stránek** píše **Funkce Rychlost stránek není zapnutá** | Zapněte funkci **Google Search Console – rychlost stránek**, nebo widget přepněte na jiná data. |
| U stránky chybí data skutečných návštěvníků | Stránka nemá dost návštěv z Chromu. Google pak ukáže jen hodnoty celého webu, u malých webů ani ty. Laboratorní test funguje vždy. |
| Skóre se mezi měřeními liší, i když se nic nezměnilo | Je to normální, laboratorní test kolísá o několik bodů. Sledujte vývoj v historii měření. |
| Položka **SEO úkoly** v menu chybí | Není zapnutá funkce **Google Search Console – SEO úkoly**, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| SEO úkoly jsou prázdné | Úkoly se poprvé spočítají do hodiny po zapnutí funkce, nebo tlačítkem **Přepočítat teď**. Berou se jen ze zapnutých funkcí (SEO audit, indexace, rychlost stránek), které už mají výsledky. |
| Opravený problém je pořád mezi úkoly | Přepočet jen čte výsledky kontrol. Spusťte znovu audit, kontrolu indexace nebo měření rychlosti a pak **Přepočítat teď**. |
| Úkol označený jako vyřešený se znovu otevřel | Při přepočtu kontrola problém pořád našla. Pokud jde o záměrný stav, použijte **Ignorovat**. |
| Tlačítko **Odeslat souhrn e-mailem** chybí, nebo nastavení píše, že týdenní e-mail potřebuje funkci Email | Zapněte v **Konfigurace → Funkce** funkci **Email** a v **Nastavení → E-mail** nastavte odesílání. |
| **SEO souhrn se nepodařilo odeslat: …** | Chybu vrátila služba e-mailu OrchardCore (například špatný SMTP server nebo heslo). Zkontrolujte **Nastavení → E-mail** a vyzkoušejte odeslání testovacího e-mailu tam. |
| Týdenní e-mail nechodí | Zkontrolujte, že je zaškrtnuté **Posílat týdenní e-mail se SEO souhrnem** a vyplnění příjemci. E-mail se posílá ve zvolený den po 7:00 (úloha běží jednou za hodinu). Podívejte se i do nevyžádané pošty. |
| V e-mailu chybí odkaz do administrace | V **Nastavení → Obecné** není vyplněná základní URL webu. |
| SEO úkoly píšou, že nejsou seřazené podle návštěvnosti | Modul není připojený k Search Console (kapitola 3), nebo se návštěvnost při posledním přepočtu nenačetla (pak se použijí předchozí hodnoty). |
| Položka **Historie** v menu chybí | Není zapnutá funkce **Google Search Console – historie metrik**, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| Historie začíná až 16 měsíců zpátky | Starší data Google neuchovává a modul je nemůže získat. Historie se prodlužuje od zapnutí funkce. |
| **Poslední aktualizace selhala: …** | Stejná příčina jako u přehledu (property, klíč, kvóta – viz výše). Po opravě klikněte na **Aktualizovat teď**. |
| Po změně property historie zmizela | Historie se ukládá pro každou property zvlášť. Nová property má vlastní historii, která se při první aktualizaci naplní posledními 16 měsíci. |
