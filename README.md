# Korean Law Search

A small Windows Forms application that searches the Korean National Law Information Center and displays only the lower-right law-content panel from the resulting page inside the application.

## Run

1. Install the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) if needed.
2. Make sure the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) is installed (it is included with current Windows versions).
3. Open PowerShell in this folder and run:

   ```powershell
   dotnet run
   ```

Enter a law name such as `민법`, then press **Search** or Enter.

## Build a standalone folder

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

The published application will be under `bin\Release\net9.0-windows\win-x64\publish`.
