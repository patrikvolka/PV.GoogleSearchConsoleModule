# Google Search Console – administrator guide

**English** · [Čeština](NAVOD.md)

The **Google Search Console Dashboard** module shows right in the admin how your website performs in Google Search:

- how many times the site appeared in search results and how many times people clicked it,
- which queries people used to find it and which pages bring the most visitors,
- which countries and devices people search from,
- what to improve on the site: queries that are just below the first page of results, and pages that get fewer clicks than their position would suggest,
- what changed compared with the previous period or with last year: which queries and pages grow, decline, appeared or disappeared,
- which queries show several pages of the site at once that compete with each other (cannibalization),
- details of a single page or a single query.

Optionally, it can also show this data as widgets on the admin home page.

The module only reads data. It never changes anything in Search Console and never submits pages to Google.

Technical details for developers are in [README.md](README.md).

---

## 1. Before you start

You will need:

- access to the site admin with the **Administrator** role (or the permissions described in section 11),
- the website verified in **Google Search Console**, with **Owner** permission there, so that you can grant access to the website,
- a Google account with access to **Google Cloud Console**,
- the **Google Search Console Dashboard** feature enabled in **Configuration → Features**. For the home page widgets, also enable **Google Search Console – widgety dashboardu** (dashboard widgets).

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
3. Enter the service account e-mail from step 1 and choose **Restricted** permission (enough to read data) or **Full**.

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
- **Save** saves the settings. With the module enabled, the site immediately tests the connection too and shows the result: a green message that the connection works, or a yellow message describing the problem (section 12).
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

## 9. Widgets on the admin home page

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

If the widget shows a message instead of data, the message describes the cause: the module is not configured, or the connection failed (section 12). Users who may manage the module also see a **Settings** link next to the message.

## 10. Key security

- The service account key is stored encrypted in the site database and is never shown in the admin.
- The service account needs only read permission in Search Console. Do not give it the Owner role.
- The encryption keys are stored with the site (in the `App_Data` folder). If the site is moved to another server without this folder, or the settings are transferred to another site, the key cannot be read and the dashboard behaves as not configured. Just paste the key into the settings again.
- If someone may have seen the key (e.g. it was in a shared folder), create a new key for the service account in Google Cloud Console, paste it into the settings and delete the old key in Google Cloud Console.

## 11. Who may use the module

The **Administrator** role has access automatically. Grant permissions to other roles in **Security → Roles**:

| Permission | What it allows |
| --- | --- |
| **Zobrazit Google Search Console** (view) | the dashboard, opportunities, comparison, cannibalization, detail and the home page widgets |
| **Spravovat Google Search Console** (manage) | module settings and the connection test; includes viewing the dashboard and widgets |

The settings page is additionally guarded by Orchard Core: if a role with the *manage* permission cannot open it, also give it the permission to manage site settings. For the home page widgets, the role needs access to the admin home page and permission to view content of the **Google Search Console** type.

## 12. Common problems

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
| Opportunities are empty | The site had few impressions in the selected period (a query or page needs at least 20), or no queries or pages meet the conditions. Try a longer period, e.g. 90 days. |
| Country names are in English | The browser has JavaScript disabled or is very old. Localized names are provided by the browser. |
| The dashboard stopped working after the site was moved | The key cannot be decrypted (section 10). Paste the key again. |
