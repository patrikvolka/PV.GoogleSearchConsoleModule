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
- jak web vidí robot a co na stránkách opravit: nefunkční stránky a odkazy, titulky, popisy, nadpisy, strukturovaná data a skóre webu (SEO audit).

Volitelně umí tato data ukázat i jako widgety na úvodní stránce administrace a přímo v editoru stránky, kterou právě upravujete.

Modul data jen čte. Nic v Search Console nemění a neodesílá do Googlu žádné stránky.

Technické podrobnosti pro vývojáře jsou v [README.cs.md](README.cs.md).

---

## 1. Než začnete

Budete potřebovat:

- přístup do administrace webu s rolí **Administrator** (nebo s oprávněními popsanými v kapitole 13),
- web ověřený v **Google Search Console** a v něm oprávnění **Vlastník**, abyste mohli přidat přístup pro web,
- Google účet s přístupem do **Google Cloud Console**,
- zapnutý modul **Google Search Console Dashboard** v **Konfigurace → Funkce** (Features). Pro widgety na úvodní stránce zapněte také **Google Search Console – widgety dashboardu**, pro panel v editoru obsahu **Google Search Console – panel v editoru obsahu** a pro procházení webu **Google Search Console – SEO audit webu**.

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
3. Zadejte e-mail servisního účtu z kroku 1 a oprávnění **Omezené** (stačí pro čtení dat) nebo **Úplné**.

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
- **Uložit** nastavení uloží. Když je modul zapnutý, web hned vyzkouší i připojení a zobrazí výsledek: zelenou zprávu **Připojení k Google Search Console je funkční**, nebo žlutou zprávu s popisem problému (kapitola 14).
- Když je některé pole vyplněné špatně, zobrazí se pod ním červená chyba a **nic se neuloží**. Klíč v takovém případě vložte znovu, z bezpečnostních důvodů se do formuláře nevrací.
- Tlačítko **Zobrazit přehled** otevře přehled dat.

## 4. Přehled výkonu ve vyhledávání

Otevřete **Nástroje → Analytika → Google Search Console → Přehled**.

Nahoře jsou záložky **Přehled**, **Příležitosti** (kapitola 5), **Srovnání** (kapitola 6) a **Kanibalizace** (kapitola 7) a pod nimi výběr:

- **Období:** posledních 7, 28, 90, 180, 365 nebo 480 dní. Výchozí období se řídí nastavením modulu.
- **Typ vyhledávání:** **Web** (běžné vyhledávání, výchozí), **Obrázky**, **Videa**, **Zprávy** (záložka Zprávy ve vyhledávání Google), **Discover** (doporučené články v aplikaci Google a na mobilu) a **Google Zprávy** (news.google.com).
- **Dotazy** (jen když je v nastavení vyplněné pole **Značkové dotazy**): **Všechny dotazy**, **Značkové dotazy** (lidé hledali přímo vás) nebo **Neznačkové dotazy** (lidé hledali téma a našli vás). Neznačkové dotazy ukazují skutečný růst webu ve vyhledávání, nezávisle na tom, jak známá je značka.
- **Včetně čerstvých dat** (mimo záložku Srovnání): přehled skončí včerejškem místo 3 dny před dneškem. Data za poslední dny ještě nejsou úplná: v grafu jsou nakreslená přerušovanou čarou a nad přehledem je upozornění, od kterého dne se mohou ještě změnit.

> Při výběru značkových nebo neznačkových dotazů Google nezapočítá anonymizované dotazy (vzácné dotazy, které z důvodu ochrany soukromí nezveřejňuje). Součty jsou proto nižší než u všech dotazů a značkové a neznačkové dohromady nedají celkový počet.

Po změně klikněte na **Použít**. Při přepnutí záložky zůstane vybrané období i typ vyhledávání.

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
- **Stejným obdobím před rokem:** odstraní vliv sezóny (Vánoce, prázdniny). Search Console uchovává data jen 16 měsíců, proto u delších období (například 365 dní) loňská data chybí. Stránka na to upozorní, zvolte pak kratší období.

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

Panel vidí jen uživatelé s oprávněním **Zobrazit Google Search Console** (kapitola 13).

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
| **Strukturovaná data** | neplatný JSON-LD, chybějící povinné a doporučené vlastnosti běžných typů (Product, Offer, Review, BreadcrumbList, FAQPage, Event, Recipe, JobPosting, VideoObject, LocalBusiness, Article a další) |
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

Kliknutím na adresu otevřete **Detail adresy**: všechny nálezy stránky s doporučením, odpověď serveru a přesměrování, odkud audit stránku našel a kolik prošlých stránek na ni odkazuje, titulek a popis s délkou, kanonickou adresu, robots, jazyk, nadpisy, obrázky, počet slov, odkazy, jazykové verze a strukturovaná data.

**Srovnání s minulým během:** od druhého vyhodnoceného auditu ukazují karty nahoře i změnu proti minulému běhu (zeleně zlepšení, červeně zhoršení). V tabulce nálezů přibude sloupec **Změna** se změnou počtu stránek (**nové** = nález v minulém běhu nebyl) a pod tabulkami seznam **Vyřešeno od minulého běhu**. Srovnání sleduje počty stránek u jednotlivých nálezů, ne konkrétní stránky.

**Export:** tlačítko **Exportovat nálezy (CSV)** na záložce Nálezy stáhne všechny nálezy (jeden řádek na nález stránky: adresa, stav, závažnost, oblast, nález, podrobnosti, související adresa, skóre stránky). Na stránce jednoho nálezu stáhne **Exportovat (CSV)** jen jeho stránky. Soubor se otevře v Excelu dvojklikem (oddělovač středník, česká diakritika).

**Vyhodnotit znovu:** tlačítko nad záložkami (jen s oprávněním *Spravovat*) použije aktuální pravidla na už uložené stránky, aniž by audit znovu procházel web. Hodí se u běhů z doby před aktualizací modulu (tam se jmenuje **Vyhodnotit výsledky**). Opravené stránky ale ukáže až nový audit.

## 11. Widgety na úvodní stránce administrace

Se zapnutou funkcí **Google Search Console – widgety dashboardu** můžete data zobrazit i na úvodní stránce administrace (Admin Dashboard).

1. Na úvodní stránce administrace přejděte do režimu úprav dashboardu a klikněte na **Přidat widget**.
2. Vyberte **Google Search Console**.
3. Zvolte **Zobrazovaná data**:
   - **Výkon ve vyhledávání** (kliknutí, zobrazení, CTR, pozice),
   - **Nejčastější vyhledávací dotazy**,
   - **Nejlepší stránky ve vyhledávání**,
   - **Vyhledávání podle zemí**,
   - **Vyhledávání podle zařízení**.
4. Zvolte **Období**: **Podle nastavení modulu**, nebo posledních 7, 28, 90, 180 či 365 dní. Widget uložte.

Widget můžete přidat víckrát, například jeden s výkonem a druhý s nejčastějšími dotazy. Velikost a pořadí widgetů nastavíte v režimu úprav dashboardu. Štítek vpravo nahoře ukazuje délku období (po najetí myší i přesná data). Tlačítko **Přehled Google Search Console** otevře celý přehled se stejným obdobím.

Když widget místo dat ukazuje hlášku, popisuje příčinu: nenakonfigurovaný modul nebo chybu spojení (kapitola 14). Uživatelé, kteří smí modul spravovat, u hlášky uvidí i odkaz **Nastavení**.

## 12. Bezpečnost klíče

- Klíč servisního účtu je v databázi webu uložený šifrovaně a v administraci se nikdy nezobrazuje.
- Servisní účet potřebuje v Search Console jen oprávnění ke čtení. Nedávejte mu roli Vlastník.
- Šifrovací klíče jsou uložené u webu (ve složce `App_Data`). Když se web přesune na jiný server bez této složky, nebo se nastavení přenese na jiný web, klíč nepůjde přečíst a přehled se bude chovat jako nenakonfigurovaný. Stačí v nastavení vložit klíč znovu.
- Když klíč někdo mohl vidět (třeba ležel ve sdílené složce), vytvořte v Google Cloud Console u servisního účtu nový klíč, vložte ho do nastavení a starý klíč v Google Cloud Console smažte.

## 13. Kdo smí modul používat

Role **Administrator** má přístup automaticky. Jiné roli oprávnění přidělíte v **Zabezpečení → Role**:

| Oprávnění | Co povoluje |
| --- | --- |
| **Zobrazit Google Search Console** | přehled, příležitosti, srovnání, kanibalizace, detail, widgety na úvodní stránce, panel v editoru obsahu a výsledky SEO auditu |
| **Spravovat Google Search Console** | nastavení modulu, test připojení, spuštění, zastavení a nové vyhodnocení SEO auditu; zahrnuje i zobrazení přehledu a widgetů |

Stránku nastavení navíc hlídá OrchardCore: pokud se roli s oprávněním *Spravovat* neotevře, přidejte jí také oprávnění ke správě nastavení webu. Pro widgety na úvodní stránce potřebuje role přístup k úvodní stránce administrace a oprávnění zobrazit obsah typu **Google Search Console**.

## 14. Časté problémy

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
| Srovnání ukazuje velký propad a upozornění na 16 měsíců | Srovnávané období je starší, než Search Console uchovává data. Zvolte kratší období (kapitola 6). |
| **Regulární výraz značky …** (chyba v nastavení) | Výraz obsahuje chybu nebo konstrukci, kterou Search Console nepodporuje (například `(?=`). Použijte jednoduché varianty oddělené `\|`. |
| Výběr **Dotazy** se nezobrazuje | V nastavení není vyplněné pole **Značkové dotazy** (kapitola 3). |
| Kanibalizace je prázdná | Žádný dotaz nemá aspoň dvě stránky s 10 % zobrazení, nebo je období krátké. Zkuste delší období. |
| Příležitosti jsou prázdné | Web má za zvolené období málo zobrazení (dotaz nebo stránka potřebuje aspoň 20), nebo žádné dotazy ani stránky nesplňují podmínky. Zkuste delší období, například 90 dní. |
| Panel v editoru obsahu se nezobrazuje | Není zapnutá funkce **Google Search Console – panel v editoru obsahu**, modul není nakonfigurovaný, typ obsahu nemá část Autoroute, položka ještě není uložená, nebo nemáte oprávnění **Zobrazit Google Search Console**. |
| Panel píše, že položka není publikovaná | Google zná jen publikované stránky. Po publikování se data objeví, až Google stránku najde (obvykle za několik dní až týdnů). |
| Panel nemá žádná data, i když stránka ve vyhledávání je | Zkontrolujte, že property v nastavení odpovídá adrese webu (kapitola 3). Po změně adresy stránky Google zná zatím jen starou adresu, data pro novou přibudou postupně. |
| Názvy zemí jsou anglicky | Prohlížeč má vypnutý JavaScript nebo je velmi starý. České názvy doplňuje prohlížeč. |
| Po přesunu webu přehled přestal fungovat | Klíč nejde dešifrovat (kapitola 12). Vložte klíč znovu. |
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
