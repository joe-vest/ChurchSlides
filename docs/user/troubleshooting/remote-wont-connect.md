---
id: remote-wont-connect
title: The phone remote won't connect
summary: Get the phone remote working when the page won't open or the phone can't reach the computer.
type: troubleshooting
index: ["phone remote: won't connect", "phone remote: page won't open", "phone remote: buttons are gray", "Reconnecting", "Scan the QR code on the church computer again", "No network found", "Port: in use by another program", firewall, Wi-Fi, private network, "QR code: doesn't work", "Not presenting: on the phone", "App password: doesn't work"]
see-also: [set-up-remote, use-remote, settings]
covers: [REM-002, REM-003, REM-004, REM-010, REM-012]
---

## What you see

One of these:

- You scan the QR code, and the page doesn't open.
- The phone says "Reconnecting…" or "Scan the QR code on the church computer again."
- The page opens, but its buttons are gray.
- Home has no **📱 Remote** button.

## Why it happens

The phone talks to the computer directly, over your church's own Wi-Fi. It fails if they're on different networks or if Windows blocks the phone. It also fails if the computer's address changed after you scanned the code.

## Fix

Try these in order, and stop when the phone works.

1. On the computer, open [**Settings ▸ This computer**](../screens/settings.md#this-computer). Under **Phone remote**, check that **On** is selected. If it isn't, select it and click **Save**.
2. Read the line below **Port**. If it starts "Running: http://", go on. If not, see the table below.
3. Check that the phone uses the same Wi-Fi network as the computer. Mobile data doesn't work, and a guest network often doesn't either.
4. On [Home](../screens/home.md), click **📱 Remote** and scan the QR code again. The old address may have stopped working.
5. In Windows, open the settings of the network the computer uses. Set its type to "Private network".
6. In Windows, search for "Allow an app through Windows Firewall". Find ChurchSlides in the list and select "Private". You may need an administrator.
7. Restart the computer, then scan the code again.

| The line in Settings | What to do |
|---|---|
| "Off" | Select **On**, then click **Save**. |
| "Running on port 8088. No network found." | Connect the computer to the church's network. Then click **📱 Remote** on Home. |
| "Port 8088 is in use by another program. Choose another port." | Type another number in **Port**, such as 8089, and click **Save**. Scan the new QR code with each phone. |
| "The phone remote couldn't start. The log has the details." | Close ChurchSlides and open it again. If it happens again, [report it](report-a-problem.md). |

## If the page opens but doesn't work

- *It says "Not presenting".* Click [**Rehearse** or **Go Live**](../present/start-and-stop-presenting.md) on the computer. The phone can't start the Service.
- *It says "Scan the QR code on the church computer again."* The access code was changed. Click **📱 Remote** on Home and scan the new one.
- *It keeps saying "Reconnecting…".* The phone lost the Wi-Fi, or ChurchSlides was closed. It can also mean that eight phones are connected already, and that's the most it can take.

## If another program can't connect

Follow steps 1 to 3 and 5 to 7 above, with the other computer in place of the phone. Then check these:

- **App password** in **Settings ▸ This computer** isn't empty, and you clicked **Save**.
- The program has the same password, with the same capitals and spaces.
- The program has the address and port from the line that starts "Running: http://".

You can run the whole Service without a phone, with the mouse, the keyboard or a clicker.
