using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace KoreanLawSearch;

public sealed class MainForm : Form
{
    private const string SearchBaseUrl =
        "https://www.law.go.kr/lsSc.do?section=&menuId=1&subMenuId=15&tabMenuId=81&eventGubun=060101&query=";

    private readonly TextBox lawNameTextBox = new();
    private readonly Button searchButton = new();
    private readonly Panel resultsBorder = new();
    private readonly WebView2 resultsBrowser = new();
    private readonly ToolStripStatusLabel statusLabel = new();

    public MainForm()
    {
        Text = "Korean Law Search";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 600);
        Size = new Size(1200, 800);

        BuildLayout();
        Shown += MainForm_Shown;
    }

    private void BuildLayout()
    {
        var header = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 3,
            Dock = DockStyle.Top,
            Padding = new Padding(12),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var label = new Label
        {
            Anchor = AnchorStyles.Left,
            AutoSize = true,
            Text = "Law name:",
            Margin = new Padding(0, 8, 10, 0),
        };

        lawNameTextBox.Dock = DockStyle.Fill;
        lawNameTextBox.Font = new Font(lawNameTextBox.Font.FontFamily, 11);
        lawNameTextBox.PlaceholderText = "Enter a law name (for example: 민법)";
        lawNameTextBox.Margin = new Padding(0, 3, 10, 0);
        lawNameTextBox.KeyDown += LawNameTextBox_KeyDown;

        searchButton.AutoSize = true;
        searchButton.Text = "Search";
        searchButton.Padding = new Padding(12, 2, 12, 2);
        searchButton.Click += SearchButton_Click;

        header.Controls.Add(label, 0, 0);
        header.Controls.Add(lawNameTextBox, 1, 0);
        header.Controls.Add(searchButton, 2, 0);

        resultsBorder.BackColor = BackColor;
        resultsBorder.BorderStyle = BorderStyle.FixedSingle;
        resultsBorder.Dock = DockStyle.Fill;
        resultsBorder.Margin = new Padding(12, 0, 12, 8);
        resultsBorder.Padding = new Padding(1);

        resultsBrowser.BackColor = Color.White;
        resultsBrowser.DefaultBackgroundColor = Color.White;
        resultsBrowser.Dock = DockStyle.Fill;
        resultsBrowser.Visible = false;
        resultsBrowser.NavigationStarting += ResultsBrowser_NavigationStarting;
        resultsBrowser.NavigationCompleted += ResultsBrowser_NavigationCompleted;
        resultsBorder.Controls.Add(resultsBrowser);

        var statusStrip = new StatusStrip();
        statusLabel.Text = "Starting browser...";
        statusStrip.Items.Add(statusLabel);

        Controls.Add(resultsBorder);
        Controls.Add(header);
        Controls.Add(statusStrip);
        AcceptButton = searchButton;
    }

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        try
        {
            await resultsBrowser.EnsureCoreWebView2Async();
            resultsBrowser.CoreWebView2.Settings.AreDevToolsEnabled = false;
            statusLabel.Text = "Ready";
            lawNameTextBox.Focus();
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Browser initialization failed";
            MessageBox.Show(
                this,
                "Microsoft Edge WebView2 could not be started. Install the WebView2 Runtime and try again.\n\n" + ex.Message,
                "Browser error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void SearchButton_Click(object? sender, EventArgs e) => Search();

    private void LawNameTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }

        e.SuppressKeyPress = true;
        Search();
    }

    private void Search()
    {
        var lawName = lawNameTextBox.Text.Trim();
        if (lawName.Length == 0)
        {
            MessageBox.Show(this, "Please enter a law name.", "Law name required",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            lawNameTextBox.Focus();
            return;
        }

        if (resultsBrowser.CoreWebView2 is null)
        {
            MessageBox.Show(this, "The browser is still starting. Please try again in a moment.",
                "Please wait", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var searchUrl = SearchBaseUrl + Uri.EscapeDataString(lawName);
        resultsBrowser.Visible = false;
        resultsBrowser.CoreWebView2.Navigate(searchUrl);
    }

    private void ResultsBrowser_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        statusLabel.Text = "Loading...";
        searchButton.Enabled = false;
    }

    private async void ResultsBrowser_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        searchButton.Enabled = true;

        if (!e.IsSuccess)
        {
            resultsBrowser.Visible = false;
            statusLabel.Text = $"Page load failed ({e.WebErrorStatus})";
            return;
        }

        try
        {
            await ShowOnlyLawContentPanelAsync();
            resultsBrowser.Visible = true;
            statusLabel.Text = "Ready";
        }
        catch (Exception ex)
        {
            resultsBrowser.Visible = false;
            statusLabel.Text = "Could not isolate the law content panel";
            MessageBox.Show(this, ex.Message, "Display error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ShowOnlyLawContentPanelAsync()
    {
        if (resultsBrowser.CoreWebView2 is null)
        {
            return;
        }

        const string script = """
            (() => {
                const panel = document.getElementById('bodyContentTOP');
                if (!panel) return false;

                let style = document.getElementById('law-search-panel-only');
                if (!style) {
                    style = document.createElement('style');
                    style.id = 'law-search-panel-only';
                    document.head.appendChild(style);
                }

                // Move the live panel to the document root. This avoids depending on
                // the site's nested split-pane dimensions, while preserving the same
                // element so later AJAX updates still reach it by ID.
                if (panel.parentElement !== document.body) {
                    document.body.appendChild(panel);
                }

                style.textContent = `
                    html, body {
                        margin: 0 !important;
                        padding: 0 !important;
                        width: 100% !important;
                        height: 100% !important;
                        overflow: hidden !important;
                    }
                    body > *:not(#bodyContentTOP):not(#law-search-panel-only) {
                        display: none !important;
                    }
                    #bodyContentTOP {
                        display: block !important;
                        position: fixed !important;
                        inset: 0 !important;
                        box-sizing: border-box !important;
                        width: 100vw !important;
                        height: 100vh !important;
                        margin: 0 !important;
                        padding: 8px !important;
                        overflow: auto !important;
                        background: white !important;
                        z-index: 2147483647 !important;
                    }
                    #viewwrapCenter {
                        width: 100% !important;
                        min-height: 100% !important;
                        margin: 0 !important;
                        padding: 0 !important;
                    }
                `;

                panel.scrollTop = 0;
                panel.scrollLeft = 0;
                return true;
            })();
            """;

        await resultsBrowser.CoreWebView2.ExecuteScriptAsync(script);
    }
}
