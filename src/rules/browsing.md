## Web browsing: OBSCURA FIRST, CHROME SECOND

Follow this order for every web page:

1. **obscura**: always try it first. Navigate with waitUntil "domcontentloaded" and read the page in the same step.
2. **The user's own browser**: only if obscura cannot do it. Use the `browse` tools if they are available, otherwise OpenCode's in-app browser. That means one of these:
   - obscura gives an error or an empty page, or the site blocks it
   - the page needs the user's login, or is a form, job application, email or online document
   - the user asks for their own browser or wants to watch the page

- Try obscura at most twice for a page, then switch and say in one short sentence why.
- All chats share one obscura page. Check that the returned URL is the one you opened. If it is not, navigate again. Do not call browser_close, because another chat may be using the page.
- Never type passwords or payment details into obscura. Do not fake a user agent or try to get around CAPTCHAs, logins or blocks.
