# ChurchSlides app API

For programs on the church network that move the slides and show where the service is, such as Sermon Prompter.

**Status: built (C11.4a), except the pictures**, which come with C11.4b (`docs/plans/C11.4.md`); until then their paths answer 404. This file is corrected if the build differs.

## Connecting

- Address: `http://<church PC>:8088`. The port can be changed in ChurchSlides, **Settings ▸ This computer**, where the phone remote must be **On** and an **App password** set.
- Plain HTTP, local network only. Other addresses get 403.
- Every request carries the password as HTTP Basic authentication with an empty user name: `Authorization: Basic ` + base64 of the UTF-8 text `:password`. Any password works, whatever its length or characters.
- Try it: `curl -u ":password" http://192.168.1.20:8088/api/app/state`

```csharp
client.DefaultRequestHeaders.Authorization =
    new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + password)));
```

## Requests

| Request | Answer |
|---|---|
| `GET /api/app/state` | 200, the state |
| `POST /api/app/next` | 200, the state after the move. No body needed |
| `POST /api/app/previous` | 200, the state after the move. No body needed |
| `GET /api/app/slides` | 200, every slide in the Service |
| `GET /api/app/slides/{item}/{slide}/small.jpg` | 200, JPEG that fits 160×100 (part b) |
| `GET /api/app/slides/{item}/{slide}/medium.jpg` | 200, JPEG that fits 320×200 (part b) |

Errors: 401 wrong or missing password, or none is set in ChurchSlides. 403 not a local address. 404 unknown path or slide. 500 something failed in ChurchSlides, which goes on running.

## State

```json
{
  "open": true,
  "presenting": true,
  "mode": "live",
  "screen": "normal",
  "revision": "k3f9-12",
  "previous": { "item": "<guid>", "slide": "<guid>", "show": "Sermon", "number": 8, "count": 9, "title": "Point 3", "text": "Grace is free" },
  "current":  { "item": "<guid>", "slide": "<guid>", "show": "Sermon", "number": 9, "count": 9, "title": "John 3:16", "text": "For God so loved…" },
  "next":     { "item": "<guid>", "slide": "<guid>", "show": "Closing Song", "number": 1, "count": 6, "title": "Verse 1", "text": "…" }
}
```

| Field | Meaning |
|---|---|
| `open` | A Service is open. When false, there are no slides |
| `presenting` | Rehearse or Live is running. When false, Next and Previous do nothing |
| `mode` | `live` or `rehearse`; left out while not presenting |
| `screen` | `normal`, `black`, `clear` or `logo`. Unless `normal`, the projector isn't showing the slide as it is |
| `revision` | Changes when slides may have changed. Compare it only for equality. It can be empty for an instant while the server starts |
| `previous`, `next` | Where Previous and Next go. Left out at either end of the Service and while not presenting |
| `current` | The slide showing, or the selected slide while not presenting. Can be left out |
| `item` | The Service entry. The same Show can be in a Service twice, so compare `item` and `slide`, not titles |
| `number`, `count` | The slide's place in its Show |
| `title` | The Slide title, or "Slide 4" when it has none. Never projected |
| `text` | The slide's words, with line breaks. May be empty |

Fields without a value are left out. Ignore fields you don't know.

## Slides

```json
{
  "revision": "k3f9-12",
  "items": [
    { "item": "<guid>", "number": 1, "title": "Sermon", "choosable": true,
      "slides": [ { "slide": "<guid>", "number": 1, "title": "Point 1", "text": "…", "skipped": false, "color": "#1A73E8" } ] }
  ]
}
```

`choosable` is false for an entry with no slides. Next and Previous pass over a `skipped` slide. `color` is the Slide title's color, left out when neutral.

## How to use it

1. **Ask for the state about once a second.** It's small and cheap. There is no event stream for programs.
2. **Never send a move twice.** If a Next or Previous fails or times out, it may still have happened: get the state and show it. Switch off automatic retries; in .NET, `PooledConnectionLifetime = TimeSpan.Zero`, as `FreeShowRemote` does.
3. **Show the state a move returns** at once, without a second request. If `current` has the same `item` and `slide` as before, it didn't move: usually the end of the Service, or not presenting.
4. **Warn before leaving the sermon.** When `next.item` differs from `current.item`, Next goes to another Show and stops any audio. The same holds for `previous`.
5. **Pictures:** when `revision` changes, get the list again, and ask for the pictures again with `If-None-Match` and the `ETag` you were given; 304 means yours is still right. Fetch at most two at a time. They show the slide even while the screen is black.
6. ChurchSlides may be closed, restarted or not presenting. Keep asking, and show it as a state, not an error.

## In Sermon Prompter

- Put `FreeShowRemote` and a new `ChurchSlidesRemote` behind one small interface, and let the setup window choose. FreeShow's default port is 5506, ChurchSlides' is 8088.
- `MoveAsync` returns the new state here, so the wait-and-look-again step after a FreeShow move isn't needed.
- Only forward and back: there is no request to jump to a slide.
- A label could be "Slide 4 of 9 · Point 2".
