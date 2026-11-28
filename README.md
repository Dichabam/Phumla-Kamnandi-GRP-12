# Phumla Kamnandi Hotel Management System

Group 12's hotel booking project includes the original Windows desktop application and a separate browser demo.

## Desktop application

The desktop app is a Windows Forms application using a local SQL Server database. It includes booking, guest, room, employee, and reporting screens, with room availability checks and seasonal pricing.

To open it, use Visual Studio to open the Phumla Kamnandi GRP-12.sln solution, restore the NuGet packages, confirm the SQL Server LocalDB setup and connection string in App.config, then run the solution. The database file may need to be available locally.

## Browser demo

The static demo is in the docs folder. Open docs/index.html in a browser to use it locally. It adapts to desktop and mobile screens and needs no server or package installation.

The demo includes an overview, searchable bookings, room availability, reports, booking creation and editing, date and room conflict checks, and seasonal price estimates. The booking form can be minimised and restored, or expanded to fill the screen. The app also has a fullscreen control.

The browser demo is separate from the desktop database. It uses fictional sample data and saves changes in the current browser only. “Record deposit” is a demo action and does not process a payment. Use “Restore sample data” to reset the demo.

### Publish with GitHub Pages

The workflow in .github/workflows/deploy-demo.yml publishes the docs folder when changes reach the master or main branch. In the GitHub repository, open **Settings → Pages** and set **Source** to **GitHub Actions**. After the workflow succeeds, GitHub Pages will show the published address in the repository settings.

For this repository, the expected address is:

<https://dichabam.github.io/Phumla-Kamnandi-GRP-12/>

### Project team

- Dichaba Mofokeng
- Khumiso Motata
- Simon Baraka
- Rearabilwe Kgokong

Semester project for Information Systems.
