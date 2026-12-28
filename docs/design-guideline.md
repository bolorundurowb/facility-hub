# Design guideline

This guideline keeps Facility Hub screens consistent. Use it when you add or change anything in the web client. Shared colours, type sizes and spacing live in [`src/FacilityHub/ClientApp/src/styles/_tokens.scss`](../src/FacilityHub/ClientApp/src/styles/_tokens.scss). Components should use those values rather than choosing their own.

## Principles

- Make each screen clear before making it decorative.
- Give each screen one main action.
- Make the same action look the same wherever it appears.
- Keep every screen usable on a phone.

## Colour

Build on the logo colours: indigo `#2C228C` and teal `#1FA79A`. Name colours by purpose.

| Token | Use |
| --- | --- |
| Primary | Main actions, links and the current navigation item |
| Secondary | Supporting actions and the teal accent |
| Success | Completed or repaired states |
| Warning | Items that need attention |
| Danger | Destructive actions and errors |
| Surface | Page and card backgrounds |
| Border | Dividers, inputs and cards |
| Text and muted text | Body copy and supporting copy |

Do not put raw colour codes in components. Keep red for destructive actions. Text and controls must meet WCAG 2.2 AA contrast: 4.5:1 for normal text and 3:1 for large text and user-interface parts.

## Typography

Keep Quicksand. Use the shared sizes for page titles, section titles, body text and help text. Write headings, labels and buttons in sentence case.

## Spacing

Use the 4px scale: 4, 8, 16, 24 and 32. Use one corner radius for controls and one for cards.

## Buttons

| Style | Use |
| --- | --- |
| Primary | The main action on a screen or in a dialog |
| Secondary | Cancel and other supporting actions |
| Text | Low-emphasis actions such as Back |
| Danger | Delete and other destructive actions |

In a dialog, put Cancel first and the main action last. Name the action, for example **Schedule repair** rather than **Update status**. Every visible button must do something.

## Forms

- Show a visible label linked to its input with `for` and `id`.
- Put help text below the field.
- Put errors beside the field they describe, or in an alert at the top of the form when the error applies to the whole form.
- Clear old errors when a dialog is reopened.
- Password fields must state the real rules: at least 8 characters, a capital letter, a number and a special character. Tick each rule off as the user types.

## Status badges

Always show the status as text. Use one colour for each issue status:

| Status | Colour token |
| --- | --- |
| Filed | `--fh-status-filed` |
| Validated | `--fh-status-validated` |
| Repair scheduled | `--fh-status-repair-scheduled` |
| Repaired | `--fh-status-repaired` |
| Closed | `--fh-status-closed` |
| Duplicate | `--fh-status-duplicate` |

## Lists and tables

Use a table on wide screens and cards on phones. Details must open through a real link, so the destination can be reached with the keyboard, opened in a new tab and copied.

## Page states

Every screen that loads data must define its loading, empty, error and success states. If a load fails, stop the loading indicator and show an error with a **Try again** button. Empty states should be neutral and explain the next step.

## Dates

Use one date format and one date-and-time format everywhere:

- Date: `26 Dec 2026`
- Date and time: `26 Dec 2026, 4:08 pm`

Format dates with `en-NG`, and fall back to `en-GB` if that locale is unavailable.

## Wording

Use plain UK English. Prefer these terms:

| Use | Avoid |
| --- | --- |
| Sign in | Log in |
| Sign out | Log out |
| Cancel | Close, when dismissing a dialog without saving |
| Phone number | Name, when the value is a telephone number |
| Schedule repair | Update status |

Do not show internal identifiers, such as a user ID, on profile screens. Greet a user by name when a name is available, otherwise by email address, otherwise with **Welcome**.

## Accessibility

Aim for WCAG 2.2 AA.

- Every main task must be possible with a keyboard.
- Show a visible focus style.
- Give icon-only buttons an accessible name.
- Give informative images alternative text.
- Keep text and controls at the contrast ratios above.
