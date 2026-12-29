---
id: set-up-projectors
title: Set up the projectors
summary: Connect ChurchSlides to one or two InFocus projectors through their serial ports, and see whether they answer.
type: task
index: ["projector: setting up", "projector: finding its port", "projector: testing", "projector: doesn't answer", "InFocus", "serial port", "COM port", "Bluetooth adapter", "RS-232", "Projectors tab", Test, "Not set up", "Connecting…"]
see-also: [control-projectors, settings, settings-list, projector-shows-desktop]
covers: [PRJ-001, PRJ-005]
---

ChurchSlides can connect to up to two InFocus projectors, turn them on and off, and blank them. You set this up once, on the computer that is connected to them.

## Before you start

- Each projector needs a serial (RS-232) connection to this computer: a cable, or a Bluetooth adapter on the projector.
- A Bluetooth adapter must be paired with this computer in Windows. Set it to 9600 baud, 8 data bits, no parity, 1 stop bit and no flow control.
- Close any other program that controls the projectors. Only one program can use a port.

## Steps

1. Find each projector's port, such as COM7. [Find the port](#find-the-port) shows how.
2. On [Home](../screens/home.md), click **Settings**.
3. Click the [**Projectors**](../screens/settings.md#projectors) tab.
4. In **Name**, type a name you'll recognize, such as "Front".
5. In **Port**, choose the projector's port.
6. Do the same in the other box if you have two projectors.
7. Click **Save**. The line below each name says "Connecting…", then the projector's state.
8. Turn the projector on with its own remote, and wait until the line says "On".
9. Click **Test**. That projector goes blank for 3 seconds.

## Result

ChurchSlides knows both projectors, and **Projectors** is in the toolbar on Home. You can now [control the projectors](control-projectors.md) from there. ChurchSlides connects to them by itself each time it starts.

## Find the port

For a Bluetooth adapter:

1. In Windows, open the Bluetooth settings and look for "More Bluetooth settings".
2. Click "COM Ports" in the window that opens.
3. Find the adapter's line that says "Outgoing". Its port is the one you need, not the "Incoming" one.

For a cable, open Device Manager in Windows and look under "Ports (COM & LPT)".

## Tips

- If **Test** blanks the wrong projector, swap the two ports, not the names. Then click **Save**.
- To stop using a projector, choose "None" in **Port** and click **Save**.

## If something goes wrong

- *It says that the port "is in use by another program".* Close the other program that controls the projectors. ChurchSlides tries again by itself.
- *It says that the port "doesn't connect".* Check that the projector has power at the wall and that the adapter's light is on.
- *It says "The projector doesn't answer".* Check that you chose the "Outgoing" port, and that the adapter is set up as described above.
- *The port says "(not connected)".* Windows doesn't have that port now. Connect the adapter, then close Settings and open it again.
- *Test is gray.* Click **Save** first.

A projector that doesn't answer never holds up the slides.
