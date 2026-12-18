# Google Search Console – administrator guide

**English** · [Čeština](NAVOD.md)

The **Google Search Console Dashboard** module shows right in the admin how your website performs in Google Search:

- how many times the site appeared in search results and how many times people clicked it,
- which queries people used to find it and which pages bring the most visitors,
- which countries and devices people search from,
- what to improve on the site: queries that are just below the first page of results, and pages that get fewer clicks than their position would suggest,
- what changed compared with the previous period or with last year: which queries and pages grow, decline, appeared or disappeared,
- which queries show several pages of the site at once that compete with each other (cannibalization),
- details of a single page or a single query,
- how a crawler sees the site and what to fix on its pages: broken pages and links, titles, descriptions, headings, structured data and a site score (SEO audit),
- which published pages Google has in its index and why the others are not (indexing).

Optionally, it can also show this data as widgets on the admin home page and right in the editor of the page you are editing.

The module only reads data. It never changes anything in Search Console and never submits pages to Google. The only exception is submitting a sitemap, which you have to allow explicitly in the settings (section 11).

Technical details for developers are in [README.md](README.md).

---

## 1. Before you start

You will need:

- access to the site admin with the **Administrator** role (or the permissions described in section 14),
- the website verified in **Google Search Console**, with **Owner** permission there, so that you can grant access to the website,
- a Google account with access to **Google Cloud Console**,
- the **Google Search Console Dashboard** feature enabled in **Configuration → Features**. For the home page widgets, also enable **Google Search Console – widgety dashboardu** (dashboard widgets), for the panel in the content editor **Google Search Console – panel v editoru obsahu** (content editor panel) for crawling the site **Google Search Console – SEO audit webu** (website SEO audit) and for the indexing check **Google Search Console – indexace** (indexing).

The module is free (MIT license) and needs no license key.

## 2. Setting up Google

The website connects to Search Console through a **service account**: a technical Google account with read-only access to your website's data.

### Step 1: service account and key

1. Open [Google Cloud Console](https://console.cloud.google.com/) and select or create a project.
2. In **APIs & Services → Library**, search for **Google Search Console API** and click **Enable**.
3. In **IAM & Admin → Service Accounts**, click **Create service account**, enter a name (e.g. *web-search-console*) and finish the wizard. It needs no roles in the project.
4. Open the new account, go to the **Keys** tab → **Add key → Create new key** → type **JSON**. A `.json` file is downloaded.
5. Note the service account e-mail (it looks like `web-search-console@project-name.iam.gserviceaccount.com`).

> The key file is a password to your website's data. Do not send it by e-mail or leave it in shared folders. Delete it from your computer after pasting it into the admin.

If you already have a service account for another Google service (e.g. Google Analytics), you can use the same project and account. Just enable the Google Search Console API in the project and add the service account to Search Console (step 2).

### Step 2: website access in Search Console

1. In [Google Search Console](https://search.google.com/search-console), select your website (property) in the top left.
2. Open **Settings → Users and permissions** and click **Add user**.
3. Enter the service account e-mail from step 1 and choose **Restricted** permission (enough to read data) or **Full**. The Full permission is needed only for submitting sitemaps from the module (section 11).

### Step 3: property address

The module settings need the exact property name as Search Console shows it in the property list in the top left:

| Property type in Search Console | What to enter in the settings |
| --- | --- |
| **Domain** (e.g. `example.com`, covers all subdomains and both http and https) | `sc-domain:example.com` |
| **URL prefix** (e.g. `https://www.example.com/`) | the exact address including `https://` and `www` if used, e.g. `https://www.example.com/` |

> The address must match the property exactly. `https://example.com/` and `https://www.example.com/` are two different properties for Search Console. The module adds the trailing slash itself.

## 3. Module settings

Open **Settings → Integrations → Google Search Console**.

| Field | What to enter |
| --- | --- |
| **Enable Google Search Console module** | Check it. Without it, no data is loaded. |
| **Website URL in Search Console** | The property from step 3, e.g. `https://www.example.com/` or `sc-domain:example.com`. |
| **Service Account Key (JSON)** | Open the downloaded key file (e.g. in Notepad), copy its entire content and paste it here. |
| **Displayed period (days)** | How many days back the dashboard shows, 7 to 480 (default 30). Search Console keeps data for 16 months. |
| **Brand queries (regular expression)** | Optional. How people search directly for your company or website, including typos. Separate variants with a vertical bar `\|`; `(?i)` at the start ignores letter case. Example: `(?i)novak\|nowak\|novák builders`. When filled in, the reports offer a choice of brand and non-brand queries (section 4). |

After saving, the key is stored **encrypted** and is never shown again. Instead you will see the blue message **A key is stored (encrypted).** with the service account e-mail.

- **Keep the key:** leave the field empty.
- **Replace the key:** paste the new JSON content.
- **Remove the key:** check **Remove the stored key**. This is not possible while the module is enabled; disable the module first.

### Testing and saving

- **Test Connection** tries the values currently in the form. You do not have to save them first. The result appears as a pop-up message, like other admin messages.
- **Save** saves the settings. With the module enabled, the site immediately tests the connection too and shows the result: a green message that the connection works, or a yellow message describing the problem (section 15).
- If a field is filled in incorrectly, a red error appears under it and **nothing is saved**. In that case paste the key again; for security reasons it is not returned to the form.
- The **View dashboard** button opens the data overview.

## 4. Search performance dashboard

Open **Tools → Analytics → Google Search Console → Dashboard**.

At the top there are the tabs **Overview**, **Opportunities** (section 5), **Comparison** (section 6) and **Cannibalization** (section 7), and below them the filter:

- **Period:** the last 7, 28, 90, 180, 365 or 480 days. The default period follows the module settings.
- **Search type:** **Web** (regular search, default), **Image**, **Video**, **News** (the News tab in Google Search), **Discover** (recommended articles in the Google app and on mobile) and **Google News** (news.google.com).
- **Queries** (only when the **Brand queries** field is filled in the settings): **All queries**, **Brand queries** (people searched for you directly) or **Non-brand queries** (people searched for a topic and found you). Non-brand queries show the real growth of the site in search, regardless of how well-known the brand is.
- **Include fresh data** (except on the Comparison tab): the dashboard ends yesterday instead of 3 days before today. Data for the last days is not complete yet: the chart draws it with a dashed line and a notice above the dashboard says from which day it may still change.

> When brand or non-brand queries are selected, Google does not count anonymized queries (rare queries it does not disclose for privacy reasons). The totals are therefore lower than for all queries, and brand plus non-brand do not add up to the overall total.

Click **Apply** after a change. When you switch tabs, the selected period and search type stay.

For **Discover** and **Google News**, Google reports neither search queries nor a position. The query table is therefore empty with an explanation, and "—" is shown instead of the position.

**The cards at the top** summarize the whole period:

| Value | Meaning |
| --- | --- |
| **Total Clicks** | how many times people clicked your site in search results |
| **Total Impressions** | how many times your site appeared in search results |
| **Average CTR** | clicks as a share of impressions (the percentage of people who saw the site in results and clicked it) |
| **Average Position** | average ranking in results; **a lower number is better** (1 = first result) |

Each card shows the period its numbers cover.

The dashboard also contains:

- **Development over time:** a chart of clicks and impressions per day,
- **Top Queries:** what people searched for when they found the site,
- **Top Pages:** which pages bring the most clicks from search,
- **Top Countries** and **Breakdown by device** (desktop, mobile, tablet).

The tables show the top 10 rows sorted by clicks. Click a query or a page to open its **detail** (section 8).

### Why the period ends before today

Google processes Search Console data with a delay and the last 2–3 days are still incomplete. The dashboard therefore intentionally ends **3 days before today**, so that the chart does not drop to zero at the end and the totals are not understated. If you want to see the latest trend as well, check **Include fresh data**.

The site remembers loaded data for **one hour**, so it does not use up the Google query quota needlessly. Saving the settings clears this memory.

## 5. Opportunities

Open **Tools → Analytics → Google Search Console → Opportunities**, or click the **Opportunities** tab on the dashboard. The page picks from the Search Console data where it makes sense to improve the site. Choose the period and search type the same way as on the dashboard.

### Queries within reach

Queries for which the site appears on average at **positions 8 to 20**, i.e. at the end of the first or on the second page of results. Few people look at the second page, so even a small improvement can bring many visits.

- The **Potential** column estimates how many extra clicks the query would bring in the same period if the site were at **position 3**.
- The table is sorted by potential, shows at most 50 queries and only those with at least 20 impressions.

**What to do:** find the page that appears for the query (in Search Console or by searching the query in Google) and add content that answers the query precisely. Using the query in a heading and linking to the page from other pages of the site also helps.

### Low CTR for the position

Pages on the **first page of results** that people click **less than half** as often as is usual for their position. For example, a page at position 3 usually has a CTR of about 11 %. If it has only 4 %, it shows up here.

- **Expected CTR** is an approximate average from public studies. Use it as a guide only; the real CTR is also affected by ads and other elements of the results page.
- **Lost clicks** estimate how many clicks the page lost in the period. The table is sorted by them (at most 50 pages with at least 20 impressions).

**What to do:** adjust the page **title** and **meta description** (in the content editor, in the SEO section) so that they describe the content accurately and invite a click.

Opportunities are not available for **Discover** and **Google News**, because Google reports neither queries nor positions for them.

## 6. Period comparison

Open **Tools → Analytics → Google Search Console → Comparison**, or the **Comparison** tab. In **Compare with**, choose:

- **Previous period:** a period of the same length right before the selected one (for example the last 28 days against the 28 days before them). Useful for spotting a drop quickly.
- **Same period a year ago:** removes the effect of the season (Christmas, holidays). Search Console keeps data for only 16 months, so for longer periods (for example 365 days) last year's data is missing. The page warns about it; then choose a shorter period.

The comparison uses complete data only, so **Include fresh data** is not offered here. The search type and the brand query choice work the same as on the dashboard.

**The cards at the top** show the clicks, impressions, CTR and position of the current period, the change (green = improvement, red = decline) and, in brackets, the value of the compared period. The CTR change is in percentage points (pp). For the position, a lower number is an improvement.

**Tables** (always 20 rows):

| Table | What it shows | What to do |
| --- | --- | --- |
| **Queries with the largest decline** | queries that brought the most clicks fewer | Check whether the page for the query dropped to a worse position (Position column, the previous value on mouse-over), or whether it is a seasonal swing. |
| **Queries with the largest growth** | queries that brought the most extra clicks | Build on what works on other pages too. |
| **New queries** | queries that were not there in the compared period | New topics people are interested in. |
| **Lost queries** | queries that disappeared in the current period (values are from the compared period) | A deleted or changed page, lost positions. |
| **Pages with the largest decline** / **growth** | pages by the change in clicks | A drop of a single page often means a change of its content, address or competition. |

For **Discover** and **Google News** only pages are compared; there are no queries or positions.

For sites with very many queries, only the 5,000 queries and pages with the most clicks are compared. The page then warns that some "new" and "lost" items may only have dropped out of the compared list.

## 7. Cannibalization

Open **Tools → Analytics → Google Search Console → Cannibalization**, or the **Cannibalization** tab.

Cannibalization happens when several pages of your site appear for one query and share its impressions. Google then does not know which page to prefer and usually ranks none of them as high as it would rank one strong page.

For each query the table shows its total clicks and impressions and, below it, the pages that have at least **10 %** of its impressions. The **Impression share** column shows how they split the query. It is sorted by how many impressions go to pages other than the strongest one. At most 50 queries with at least 20 impressions are shown.

**What to do:**

- If the pages cover the same thing, **merge them** into one and redirect the weaker one.
- If each page has a different purpose (for example a product and a how-to), **differentiate them**: a different title, heading and content focused on a different query. Link from the general page to the specific one.
- Not every row is a problem. The home page and a subpage commonly both appear for the company name.

Links to parts of a page (`…#section`) count as the same page.

## 8. Page and query detail

Click a query or a page in any table to open its detail:

- **Page detail:** the clicks, impressions, CTR and position of the page, a trend chart and the list of **queries** the page appears for. It helps you find out what people look for on the page and whether the title and content match it.
- **Query detail:** the same for a query, with the list of **pages** that appear for it. If there are several, also look at the Cannibalization tab.

The detail shows at most 250 queries or pages with the most clicks. From the detail table you can click further (from a page to a query and back). You can change the period, search type, query choice and fresh data on the detail; it stays on the same page or query. The page address at the top opens the page on the website in a new window.

For **Discover** and **Google News**, the page detail shows only the totals and the chart; the query detail is not available.

## 9. Panel in the content editor

With the **Google Search Console – panel v editoru obsahu** (content editor panel) feature enabled, editors see the Search Console data right while editing a page, without switching to the dashboard.

**Where to find the panel:** in the editor of pages that have their own address on the website (the **Autoroute** part, e.g. pages and articles):

- if the content type has the **SEO** part, the panel is in the **SEO** tab as the **Google Search Console** card,
- otherwise the panel is at the bottom, below the other parts of the editor.

The panel is not shown for a new item that has not been saved yet. The data loads only when the panel becomes visible on the screen (e.g. after switching to the SEO tab), so opening the editor is not slowed down.

**What the panel shows** (for the period from the module settings, web search):

- the **Clicks**, **Impressions**, **CTR** and **Position** of the page, each with the change against the previous period of the same length (green for an improvement, red for a decline; for the position, a lower number is an improvement),
- a tip when the page is **within reach of the first page** (average position 8 to 20) or has a **low CTR for its position** (a better title and meta description in the same SEO tab will help),
- **Top queries** the page appears for (at most 10),
- the **Page detail** and **Google Search Console dashboard** buttons. The links open in a new window, so unsaved changes in the editor are not lost.

The panel shows the data of the **published** version of the page and its public address. The data includes all variants of the address (with and without www, with and without a trailing slash); if Google knows several of them, you can expand their list below the table. The home page has the data of the site root (/).

When the **SEO audit** (section 10) is enabled too, the panel shows below the Search Console data the result of the latest evaluated audit for this page: the page score and the list of findings with their severity (e.g. a missing meta description or images without alternative text). The **Audit detail** button opens the details in a new window. If the audit did not visit the page, the section is not shown.

When **indexing** (section 11) is enabled too, the panel shows the **Indexing in Google** section: whether the page is in the index, the status reported by Google, when Google last crawled the page and when the module inspected it, and a warning when Google chose a different canonical address. The **Indexing detail** button opens the details in a new window. The section is missing until the module tracks the page (at most an hour after publishing).

Only users with the **Zobrazit Google Search Console** (view) permission see the panel (section 14).

## 10. Website SEO audit

With the **Google Search Console – SEO audit webu** (website SEO audit) feature enabled, the module's own crawler walks through the site much like a search engine crawler. It visits the pages, records their status and SEO data, evaluates them and shows what needs fixing: broken pages and links, redirects, missing or duplicate titles and descriptions, headings, images without a description, structured data errors, orphan pages and more. It sums the result up in a site score. The audit does not need the Google Search Console connection; it crawls your website directly.

### Audit settings

Open **Settings → Integrations → Google Search Console**. Below the connection settings there is the **SEO audit of the website** section:

| Field | What to enter |
| --- | --- |
| **Start address** | Where the audit starts, usually the home page. If left empty, the base URL of the site from the general settings is used. The audit visits only pages of the same website. |
| **Use the sitemap** | The audit also checks the addresses from the sitemap. Recommended. |
| **Sitemap address** | Optional. If empty, the sitemaps listed in robots.txt are used, or `/sitemap.xml`. |
| **Follow links on the pages** | The audit follows links from the visited pages. Without it, the audit checks only the start address and the sitemap. |
| **Maximum pages** | How many pages the audit visits at most (10 to 5,000, default 500). |
| **Maximum click depth** | How many clicks from the start page the audit goes at most (default 10). |
| **Delay between requests (ms)** | A pause between pages so that the audit does not overload the site (default 500 ms). If robots.txt asks for a longer pause (Crawl-delay), that one is used. |
| **Keep audit runs** | How many of the latest audits are kept (default 5). Older ones are deleted together with their results. |
| **Run automatically** | **Manually only**, or every day, week, 2 weeks or 30 days. |

Save the settings with **Save**. The **Open SEO audit** button leads to the audit page.

### Running an audit

1. Open **Tools → Analytics → Google Search Console → SEO audit**.
2. Check the start address and the limits in the box at the top and click **Run audit now**.
3. The audit runs in the background; you can leave the page. While it runs, the page shows how many pages it has processed and how many are waiting in the queue, and refreshes itself.
4. The **Cancel audit** button stops the audit after the current page. The results collected so far are kept.

Only one audit can run at a time. The audit follows the site's robots.txt rules (it does not visit pages disallowed for all crawlers, it only marks them) and identifies itself as the **PVSeoAudit** crawler, so you can also restrict it separately in robots.txt.

### Results

The **Audit runs** table shows the latest audits: when they started, the status (**Running**, **Completed**, **Cancelled**, **Interrupted**, **Failed**), the number of pages, errors and blocked pages, the site **score** and who started the audit. The **limit** badge means that the audit hit the configured number of pages and did not visit some of the found addresses. The **Results** link opens the details.

When it finishes, the audit **evaluates** the pages itself. At the top of the results you see:

- The **Website score** from 0 to 100. Every page starts at 100 and loses points for each finding (error 25, warning 8, notice 2). The site score is the average of all pages except those blocked in robots.txt. Higher is better; above 90 the site is in good shape.
- The number of findings by severity: **Errors** (the page does not work or a search engine cannot process it), **Warnings** (a problem that worsens search results) and **Notices** (a recommendation or a state to check).

The results have two tabs.

**Findings** groups the problems by area (**Technical**, **Title and description**, **Content structure**, **Structured data**, **Internal links**). Each finding shows its severity, a short explanation of what to do, and the number of pages. Click the name of a finding to open the list of affected pages with a detail (e.g. the length of the title or the number of broken links) and a related address (where the link was found, where the redirect leads, which page has the same title).

What the audit checks:

| Area | Checks |
| --- | --- |
| **Technical** | broken pages (4xx, 5xx, not loaded), broken, chained and temporary redirects, links to broken or redirected addresses, the canonical address (broken or pointing elsewhere), pages with **noindex**, the sitemap (pages with noindex, non-canonical, broken or blocked in robots.txt), mixed content (HTTP on an HTTPS page), response over 2 s, language versions (hreflang) |
| **Title and description** | missing, too long (title over 60, description over 160 characters), too short (title under 30, description under 70 characters), the same on several pages |
| **Content structure** | missing or multiple H1 headings, a skipped heading level, images without alternative text, fewer than 200 words, missing page language |
| **Structured data** | invalid JSON-LD, missing required and recommended properties of common types (Product, Offer, Review, BreadcrumbList, FAQPage, Event, Recipe, JobPosting, VideoObject, LocalBusiness, Article and others) |
| **Internal links** | orphan pages (only in the sitemap, no page links to them), pages more than 3 clicks from the start page, pages without links to the rest of the site |

The title, description, structure and internal links are checked only for pages that are meant to be in search (they loaded, have no noindex and their canonical address is the page itself).

**Addresses** lists all crawled addresses. In the **Show** field choose what you want to see:

| Option | What it shows | What to do |
| --- | --- | --- |
| **OK (2xx)** | pages that loaded | – |
| **Redirects (3xx)** | addresses that redirect elsewhere; the target and the number of redirects in the chain are below the address | Change the links on the site to point directly to the target address. Shorten redirect chains to a single redirect. |
| **Not found and other errors (4xx)** | broken pages (typically 404) | Fix or remove the link (the page with the link is shown in the address detail as **Found on**), or set up a redirect. |
| **Server errors (5xx)** | pages on which the site crashed | Hand over to a developer, check the site logs. |
| **Not loaded** | the page did not respond in time or the redirect was invalid | Check that the page is available. |
| **Blocked by robots.txt** | addresses disallowed by robots.txt | If the page should be in search, update robots.txt. |
| **Only in the sitemap** | sitemap addresses that no crawled page links to | Add links to the page from other pages of the site, or remove it from the sitemap. |

The **Address contains** field searches addresses by part of the text. The **Depth** column shows the number of clicks from the start page, the **Title** column the page title (**(missing)** means the page has no title), the **Findings** column the number of findings by severity (in color) and **Score** the page score.

From the page list of a finding and from the address detail, the **Edit** button (**Edit content item** in the detail) opens the page editor in a new window, so you can fix the problem right away. The button appears for pages with their own address (Autoroute) and for the home page; it is missing for other addresses (e.g. lists or pages of other modules).

Click an address to open the **Address detail**: all findings of the page with recommendations, the server response and redirects, where the audit found the page and how many crawled pages link to it, the title and description with their length, the canonical address, robots, language, headings, images, word count, links, language versions and structured data. With indexing enabled (section 11), there is also the **Indexing in Google** card with the index status of the page and a link to the indexing detail.

**Comparison with the previous run:** from the second evaluated audit on, the cards at the top also show the change against the previous run (green for an improvement, red for a decline). The findings table gets a **Change** column with the change in the number of pages (**new** = the finding was not in the previous run) and below the tables there is a list **Resolved since the previous run**. The comparison follows the number of pages per finding, not individual pages.

**Export:** the **Export findings (CSV)** button on the Findings tab downloads all findings (one row per finding of a page: address, status, severity, area, finding, detail, related address, page score). On the page of a single finding, **Export (CSV)** downloads only its pages. The file opens in Excel with a double click (semicolon separator, UTF-8 with diacritics).

**Evaluate again:** the button above the tabs (only with the *manage* permission) applies the current rules to the already stored pages without crawling the site again. It is useful for runs from before a module update (there it is called **Evaluate results**). Fixed pages, however, show up only in a new audit.

## 11. Indexing

With the **Google Search Console – indexace** (indexing) feature enabled, the module keeps asking Google whether the published pages of the site are in its index (just like the **URL Inspection** tool in Search Console). You can see which pages Google knows and shows in search, and why the others are not there. The feature needs a working Search Console connection (section 3) and the **Contents** and **Autoroute** modules enabled.

All published pages with their own address (the **Autoroute** part, e.g. pages and articles) and the home page are tracked. The list updates itself once an hour: new pages are added, unpublished ones disappear and changed pages are marked to be inspected again.

### Indexing settings

Open **Settings → Integrations → Google Search Console**. Below the SEO audit settings there is the **Indexing** section:

| Field | What to enter |
| --- | --- |
| **Inspect pages automatically** | Pages are inspected in the background without your intervention. Without it, pages are inspected only with the **Inspect now** button. |
| **Inspections per day** | How many pages the module inspects per day at most (1 to 2,000, default 500). Google allows 2,000 inspections per day for one property, and this limit is shared by all tools that use it for the same property. |
| **Inspect again after (days)** | After how many days an already inspected page is inspected again (default 30). |
| **Allow submitting sitemaps to Search Console** | Shows buttons for submitting a sitemap to Google on the **Sitemaps** tab. The service account then needs the **Full** permission in Search Console (section 2, step 2). Without it, the module only reads from Search Console. |

Save the settings with **Save**. The **Open indexing** button leads to the overview.

### How the inspections work

- **New** pages (not inspected yet, or with a changed address) are inspected first, then **changed** pages (published again after the last inspection) and finally pages whose last inspection is older than the set number of days.
- The daily limit is spread over the whole day: every 10 minutes only a small part is inspected (4 pages for a limit of 500). A large site is therefore inspected gradually over several days.
- The quota day follows Google's time (Pacific time); in Central Europe the quota resets at about 9 a.m.
- When Google reports the quota as exhausted, inspections stop until it resets.
- A page whose inspection failed is tried again after a day.

### Indexing overview

Open **Tools → Analytics → Google Search Console → Indexing**. The page has two tabs: **Pages** (this overview) and **Sitemaps** (see below).

At the top you see how many inspections were used today and when the quota resets, whether inspections run automatically, and when the pages were last synchronized and last inspected. Users with the *manage* permission have these buttons:

- **Inspect now** updates the list of pages and inspects up to 20 pages from the queue right away (within the daily limit, even with automatic inspections turned off),
- **Synchronize pages** only updates the list of tracked pages, it inspects nothing,
- **Settings** opens the module settings.

The cards below show the number of pages: **Tracked pages**, **Indexed**, **Not indexed**, **Not inspected yet** and **Inspection failed**. Click a card to filter the list. The filter is also in the **Show** field; **Page or address contains** searches by name or address.

For each page, the list shows:

- the **name** (opens the **Indexing detail**, see below) and the address,
- the **status**: **Indexed**, **Not indexed**, **Not indexed (error)**, **Not inspected yet** or **Inspection failed**; the **changed** or **new address** badge means that the page waits for a new inspection,
- the **status reported by Google**, e.g. *Submitted and indexed*, *Crawled - currently not indexed* or *Excluded by 'noindex' tag*,
- when Google last crawled the page and when the module inspected it,
- the **Search Console** button opens the inspection result right in Search Console, the **Inspect** button inspects the page again right away.

What to do with the most common statuses:

| Status reported by Google | What it means and what to do |
| --- | --- |
| **Submitted and indexed**, **Indexed, not submitted in sitemap** | The page is in the index. For the second status, add the page to the sitemap. |
| **Discovered - currently not indexed** | Google knows about the page but has not crawled it yet. Wait if the page is new; otherwise add links to it from other pages of the site. |
| **Crawled - currently not indexed** | Google saw the page but did not include it. Richer and more useful content and more internal links usually help. |
| **Excluded by 'noindex' tag** | The page forbids indexing. If it should be in search, remove the restriction (in the SEO settings of the page). |
| **Blocked by robots.txt** | Google may not crawl the page. Update robots.txt. |
| **Duplicate…**, **Alternate page with proper canonical tag** | Google considers the page a copy of another one. Check the canonical address and the content of the page. |
| **Not found (404)**, **Soft 404**, **Server error (5xx)**, **Redirect error** | Google could not load the page. Check that the page works (the SEO audit helps too, section 10). |
| **URL is unknown to Google** | Google has not found the page yet. Add it to the sitemap and link to it from other pages. |

### Reasons by Google

The **Reasons by Google** card groups the inspected pages by the status Google reported (e.g. *Crawled - currently not indexed* or *Excluded by 'noindex' tag*). Statuses outside the index are at the top, each with its number of pages. Click a status to filter the list to these pages only; **Clear the reason filter** removes the filter. This helps with bulk fixes: pages with the same reason usually have the same cause.

After a module update, the card fills in after the next page synchronization (within an hour, or with the **Synchronize pages** button).

### Indexing detail

Click the name of a page in the overview (or the **Indexing detail** button in the editor panel or in the SEO audit) to open the full result of the last inspection:

- **Status in Google:** the status and the reason, when the inspection took place, whether noindex blocks indexing (**Indexing allowed**), the **robots.txt** status, when Google last crawled the page, with which crawler (**Smartphone** or **Desktop**) and the result of the **Page fetch** (e.g. **Successful**, **Not found (404)**, **Server error (5xx)**),
- **Canonical address:** the address declared by the page and the address chosen by Google. When they differ, a warning is shown: Google considers the page a copy of another address. Check that the page is not a duplicate and that internal links and the sitemap point to the address you want in search results,
- **Sitemaps** in which Google found the address,
- **Referring pages** that link to the page according to Google (at most 20),
- **Rich results** (e.g. breadcrumbs or FAQ) with the number of items, errors and warnings. Google sends type names and issue texts in English.

Buttons at the top: **Edit content item** (in a new window), **Open in Search Console** and **Inspect again** (only with the *manage* permission, a configured connection and the daily limit not exhausted).

### Sitemaps

A sitemap is a list of the site's pages for search engines; it helps Google find new and changed pages faster. The **Sitemaps** tab of the indexing overview shows the result of the last sitemap check. Start the check with the **Check sitemaps** button (*manage* permission). With automatic inspections turned on (**Inspect pages automatically**), it runs by itself once a day. The sitemap check does not use the daily limit of page inspections.

- **Sitemaps in Search Console:** sitemaps submitted to Google. For each one you see when it was submitted and when Google last downloaded it, how many addresses it contains and how many errors and warnings Google found in it. The **waiting for Google** badge means that Google has not processed it yet. Details of the errors are in Search Console (**Indexing → Sitemaps**).
- **Sitemaps of the website:** sitemaps the module found on the site. It looks for them in robots.txt (Orchard Core lists the sitemaps of the **Sitemaps** module there) and among the sitemaps submitted in Search Console; if it finds none, it tries `sitemap.xml`. For each one you see the download result (number of addresses, **HTTP 404**, **Could not be downloaded**, **Empty or invalid**). The **In Search Console** column shows whether the sitemap is submitted to Google. The **not submitted** badge means that Google may not know about it.
- **Comparison with tracked pages:** how many published pages are **Missing from sitemaps** and how many addresses are **Only in sitemaps**.
  - Google finds pages missing from the sitemaps only through links. Check the sitemap settings (e.g. which content types belong in it). The page name opens the indexing detail, the **Edit** button the editor.
  - Addresses only in the sitemaps can be pages without their own address (lists, pages of other modules), or addresses of deleted or unpublished content that do not belong in the sitemap.
  - A warning about addresses **with a different host or scheme** (e.g. `http` instead of `https`, or without `www`) means a problem in the site settings: Google ignores such addresses in a sitemap.

**Submitting a sitemap:** after checking **Allow submitting sitemaps to Search Console** in the settings, a sitemap of the website that is not submitted gets a **Submit to Search Console** button, and submitted sitemaps get **Submit again** (useful after a bigger change of the site). Google usually processes the sitemap within a few days. Without the permission, submit the sitemap directly in Search Console (**Indexing → Sitemaps → Add a new sitemap**).

### What the check does not do

The indexing check does not request indexing of individual pages, and apart from an explicit sitemap submission (see above) it sends nothing to Google; it only reads the status. You can request indexing of a page manually in Search Console (the **Search Console** button next to the page, then **Request indexing**).

## 12. Widgets on the admin home page

With the **Google Search Console – widgety dashboardu** feature enabled, you can also show the data on the admin home page (Admin Dashboard).

1. On the admin home page, switch the dashboard to edit mode and click **Add widget**.
2. Choose **Google Search Console**.
3. Choose **Displayed data**:
   - **Search performance (clicks, impressions, CTR, position)**,
   - **Top search queries**,
   - **Top pages in search**,
   - **Search by country**,
   - **Search by device**.
4. Choose the **Time period**: **As in the module settings**, or the last 7, 28, 90, 180 or 365 days. Save the widget.

You can add the widget several times, e.g. one with performance and another with top queries. Set widget size and order in the dashboard edit mode. The badge in the top right shows the length of the period (the exact dates on mouse-over). The **Google Search Console dashboard** button opens the full dashboard with the same period.

If the widget shows a message instead of data, the message describes the cause: the module is not configured, or the connection failed (section 15). Users who may manage the module also see a **Settings** link next to the message.

## 13. Key security

- The service account key is stored encrypted in the site database and is never shown in the admin.
- The service account needs only read permission in Search Console (**Restricted**). Give it the **Full** permission only if you want to submit sitemaps from the module. Do not give it the Owner role.
- The encryption keys are stored with the site (in the `App_Data` folder). If the site is moved to another server without this folder, or the settings are transferred to another site, the key cannot be read and the dashboard behaves as not configured. Just paste the key into the settings again.
- If someone may have seen the key (e.g. it was in a shared folder), create a new key for the service account in Google Cloud Console, paste it into the settings and delete the old key in Google Cloud Console.

## 14. Who may use the module

The **Administrator** role has access automatically. Grant permissions to other roles in **Security → Roles**:

| Permission | What it allows |
| --- | --- |
| **Zobrazit Google Search Console** (view) | the dashboard, opportunities, comparison, cannibalization, detail, the home page widgets, the content editor panel, the SEO audit results, the indexing overview and detail, sitemaps |
| **Spravovat Google Search Console** (manage) | module settings, the connection test, starting, stopping and re-evaluating the SEO audit, manual inspection and synchronization of indexing, checking and submitting sitemaps; includes viewing the dashboard and widgets |

The settings page is additionally guarded by Orchard Core: if a role with the *manage* permission cannot open it, also give it the permission to manage site settings. For the home page widgets, the role needs access to the admin home page and permission to view content of the **Google Search Console** type.

## 15. Common problems

| Message or problem | Solution |
| --- | --- |
| **Google Search Console is not configured** | The module is not enabled, or the property or key is missing. Complete the settings (section 3). |
| **The service account does not have access to this Search Console property, or the property does not exist** | The service account e-mail has not been added in Search Console (section 2, step 2), or the property address does not match exactly (`www`, `https`, domain vs. URL prefix – section 2, step 3). |
| **The Google Search Console API is not enabled in the Google Cloud project …** | In Google Cloud Console, enable the Google Search Console API in the service account's project (section 2, step 1, item 2). It may take a few minutes to take effect. |
| **The service account key is invalid, revoked or cannot be read** | The key was deleted in Google Cloud Console, or the pasted content is incomplete. Create a new key and paste the whole file content. |
| **The JSON is not a service account key** | You pasted a different file (e.g. OAuth client credentials). The key must contain `"type": "service_account"`. |
| **The service account key is missing client_email or private_key** / **is not valid JSON** | The file content was not copied completely. Open the file again and copy everything from the first `{` to the last `}`. |
| **Enter the property as a URL prefix … or a domain …** | The address is in the wrong format. Use `https://www.example.com/` or `sc-domain:example.com`. |
| **The Google Search Console API quota has been exhausted** | Google limits the number of queries. Wait and try again later. |
| **Google Search Console is temporarily unavailable** | An outage on Google's side or a network problem. Try again later. |
| The dashboard shows zeros | The site did not appear in search during the selected period, or the property is new and Google has no data for it yet (collection starts when the site is verified in Search Console). |
| The numbers differ from Search Console | The dashboard ends 3 days before today and remembers data for an hour (section 4). Compare the same period. Small differences in CTR and position can come from rounding. |
| The comparison shows a big drop and a warning about 16 months | The compared period is older than Search Console keeps data. Choose a shorter period (section 6). |
| **The brand regular expression …** (error in the settings) | The expression contains an error or a construct Search Console does not support (e.g. `(?=`). Use simple variants separated by `\|`. |
| The **Queries** select is not shown | The **Brand queries** field is not filled in the settings (section 3). |
| Cannibalization is empty | No query has at least two pages with 10 % of impressions, or the period is short. Try a longer period. |
| The panel in the content editor is not shown | The **Google Search Console – panel v editoru obsahu** feature is not enabled, the module is not configured, the content type has no Autoroute part, the item has not been saved yet, or you do not have the **Zobrazit Google Search Console** (view) permission. |
| The panel says the item is not published | Google knows only published pages. After publishing, the data appears once Google finds the page (usually within days to weeks). |
| The panel has no data although the page is in search | Check that the property in the settings matches the site address (section 3). After the page address changes, Google knows only the old address for a while; data for the new one comes gradually. |
| Opportunities are empty | The site had few impressions in the selected period (a query or page needs at least 20), or no queries or pages meet the conditions. Try a longer period, e.g. 90 days. |
| Country names are in English | The browser has JavaScript disabled or is very old. Localized names are provided by the browser. |
| The dashboard stopped working after the site was moved | The key cannot be decrypted (section 13). Paste the key again. |
| The **SEO audit** menu item is missing | The **Google Search Console – SEO audit webu** feature is not enabled, or you do not have the **Zobrazit Google Search Console** (view) permission. |
| **The start address is not set.** | Fill in the **Start address** in the audit settings, or the base URL of the site in **Settings → General** (section 10). |
| The **Run audit now** button is missing | Only users with the **Spravovat Google Search Console** (manage) permission can start the audit. |
| The audit found only one or a few pages | The start page has no links to the same site (e.g. it redirects to another domain), it is disallowed in robots.txt, or **Follow links on the pages** is turned off. Check the result of the start address. |
| A run has the status **Interrupted** | The site restarted during the audit. Run the audit again. |
| A run has the status **Failed** | The audit could not finish because of an unexpected error (details are in the site log). Check the start address and that the site is available. |
| The results say **The results have not been evaluated yet.** | The run took place before a module update, or the evaluation failed (details in the site log). Click **Evaluate results**. |
| A finding looks wrong (e.g. the title length) | The rules are indicative: Google truncates titles by the width of the text, not by the number of characters, and not every finding is an error (e.g. an intentional noindex or a canonical to another page). Judge the finding by its explanation. |
| The **Edit** button is missing for a page | The page has no address of its own from Autoroute (e.g. a list, a search result or a page of another module), the address changed since the audit, or the audit crawled a different domain than this site. |
| The panel in the editor has no SEO audit section | The SEO audit feature is not enabled, no audit has been evaluated yet, or the audit did not visit the page (page limit, no link and no sitemap entry). |
| Many pages in the results are **Not loaded** | The site responds slowly or is overloaded. Increase the **Delay between requests**. |
| The **Indexing** menu item is missing | The **Google Search Console – indexace** feature is not enabled, or you do not have the **Zobrazit Google Search Console** (view) permission. |
| Indexing tracks no pages | The list is filled in during synchronization (once an hour, or with the **Synchronize pages** button). Only published pages with an Autoroute address and the home page are tracked. |
| The editor panel or the audit address detail has no **Indexing in Google** section | The indexing feature is not enabled, or the module does not track the page yet (synchronization runs once an hour). In the audit, the section is shown only for pages with their own address (Autoroute) and for the home page. |
| Sitemaps of the website on the **Sitemaps** tab show **Could not be downloaded** | The site cannot connect to itself at its public address (e.g. behind a proxy or on a development computer). Check that the sitemap address can be opened from the site's server. |
| Sitemaps of the website show **HTTP 404** for `sitemap.xml` | The site has no sitemap at the default address and robots.txt lists none. Enable the **Sitemaps** module and create a sitemap, or list it in robots.txt. |
| Submitting a sitemap ends with **Google refused the sitemap** | The service account does not have the **Full** permission in Search Console (section 2, step 2), or the sitemap is outside the property. |
| The **Reasons by Google** card is missing | No page has an inspection result yet, or the pages have not been synchronized since the module update. |
| **The page addresses cannot be built: the Search Console property is a domain property…** | For a domain property (`sc-domain:`), the base URL of the site must be filled in **Settings → General**; otherwise the module does not know at which address the pages are. |
| Pages stay **Not inspected yet** | Automatic inspections are turned off, the daily limit is exhausted, or inspections stopped because of an error (red message at the top of the overview). A large site is inspected gradually over several days. |
| A page inspection failed: **Google could not inspect the address** | The page address does not belong to the Search Console property (e.g. a different domain or `www`). Check the property (section 2, step 3) and the base URL of the site. |
| The status reported by Google is in English | Google returned a status the module does not know yet; the guide and the Search Console help explain it. |
