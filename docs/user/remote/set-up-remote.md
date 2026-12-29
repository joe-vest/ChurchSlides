---
id: set-up-remote
title: Set up the phone remote
summary: Turn on the phone remote, allow it through the Windows firewall and connect a phone with the QR code.
type: task
index: ["phone remote: setting up", "phone remote: connecting a phone", "phone remote: turning off", "phone remote: locking a phone out", QR code, phone, tablet, "📱 Remote", Port, "Regenerate token…", "token: of the phone remote", access code, "firewall: allowing ChurchSlides", private network, Wi-Fi, "Scan with each phone once.", App password, "Sermon Prompter", "program: moving the slides from another"]
see-also: [use-remote, remote-wont-connect, settings]
covers: [REM-001, REM-002, REM-003, REM-004, REM-010, REM-012, REM-013, REM-014]
---

A phone or tablet on the church Wi-Fi can move the slides. You set this up once on the computer, and scan a QR code once with each phone. The phone needs no app.

## Before you start

- Connect the computer and the phone to the same church network. It needs no internet.
- In Windows, the church network must be set as a private network, or phones [can't connect](../troubleshooting/remote-wont-connect.md).
- Do this before Sunday. Windows may ask for an administrator.

## Steps

1. On [Home](../screens/home.md), click **Settings**.
2. Click the [**This computer**](../screens/settings.md#this-computer) tab.
3. Under **Phone remote**, select **On**.
4. Click **Save**. The first time, a message explains what Windows may ask.
5. Click **OK** in the message.
6. If Windows asks whether ChurchSlides may use the network, allow it on private networks.
7. Look at the line below **Port**. It now starts with "Running: http://".
8. On Home, click **📱 Remote**. The **Phone Remote** window shows a QR code.
9. Open the camera on the phone, point it at the QR code and tap the link that appears.

## Result

The phone shows the ChurchSlides page. It says "Not presenting" until you click **Rehearse** or **Go Live** on the computer. Now you can [use the phone remote](use-remote.md).

## Lock out a phone

Do this when someone should no longer move the slides. Every phone stops working until it scans the new QR code, so don't do it during a service.

1. In **Settings ▸ This computer**, click **Regenerate token…**.
2. Click "New code", then click **Save**.
3. On Home, click **📱 Remote**.
4. Scan the new QR code with each phone you still want to use.

## Let another program move the slides

A program on the same network, such as Sermon Prompter, can show the slides and click Next and Previous. The phone remote must be **On**.

1. In **Settings ▸ This computer**, type a password in **App password**. Any password works.
2. Click **Save**.
3. In the other program, type this computer's address, the port and the same password.

The password crosses your network unprotected, so don't use one that matters elsewhere. To stop the program, empty **App password** and click **Save**. Phones aren't affected.

## Tips

- The phone remote stays on when you close ChurchSlides and open it again. To turn it off, clear **On** and click **Save**.
- Save the page on the phone as a bookmark, so that you find it again next Sunday. If it doesn't open then, scan the QR code again.
- Show the QR code only to people who may move the slides. Whoever scans it can do that, but can't change any words.

## If something goes wrong

- *The page doesn't open on the phone.* See [The phone remote won't connect](../troubleshooting/remote-wont-connect.md).
- *The line says that the port "is in use by another program".* Type another number in **Port**, such as 8089, and click **Save**. Then scan the new QR code.
- *The Phone Remote window says "No network found."* Connect the computer to the church network, close the window and click **📱 Remote** again.
- *There's no **📱 Remote** button on Home.* The phone remote isn't running. Check that you clicked **Save**, and read the line below **Port**.
