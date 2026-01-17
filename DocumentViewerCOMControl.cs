using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace DocumentViewerCOM
{
    /// <summary>
    /// Host object for JavaScript to C# communication.
    /// Exposed to JavaScript via window.chrome.webview.hostObjects.DocumentViewerCOMHost
    /// </summary>
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.AutoDual)]
    public class DocumentViewerCOMHostObject
    {
        private readonly DocumentViewerCOMControl _control;

        public DocumentViewerCOMHostObject(DocumentViewerCOMControl control)
        {
            _control = control;
        }

        /// <summary>
        /// Send a message from JavaScript to C#
        /// </summary>
        public void SendMessage(string message)
        {
            try
            {
                _control.HandleHostObjectMessage(message);
            }
            catch (Exception ex)
            {
                _control.SetError($"SendMessage error: {ex.Message}");
            }
        }

        /// <summary>
        /// Notify C# of zoom level change from JavaScript
        /// </summary>
        public void NotifyZoomChange(int zoomLevel)
        {
            try
            {
                _control.OnZoomChangedFromJS(zoomLevel);
            }
            catch (Exception ex)
            {
                _control.SetError($"NotifyZoomChange error: {ex.Message}");
            }
        }

        /// <summary>
        /// Notify C# of page change from JavaScript
        /// </summary>
        public void NotifyPageChange(int currentPage, int totalPages)
        {
            try
            {
                _control.OnPageChangedFromJS(currentPage, totalPages);
            }
            catch (Exception ex)
            {
                _control.SetError($"NotifyPageChange error: {ex.Message}");
            }
        }

        /// <summary>
        /// Notify C# of search results from JavaScript
        /// </summary>
        public void NotifySearchResults(int matchCount, int currentMatch)
        {
            try
            {
                _control.OnSearchResultsFromJS(matchCount, currentMatch);
            }
            catch (Exception ex)
            {
                _control.SetError($"NotifySearchResults error: {ex.Message}");
            }
        }

        /// <summary>
        /// Notify C# that document has loaded
        /// </summary>
        public void NotifyDocumentLoaded()
        {
            try
            {
                _control.OnDocumentLoadedFromJS();
            }
            catch (Exception ex)
            {
                _control.SetError($"NotifyDocumentLoaded error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get control data
        /// </summary>
        public string GetData()
        {
            try
            {
                return _control.GetControlData();
            }
            catch (Exception ex)
            {
                _control.SetError($"GetData error: {ex.Message}");
                return string.Empty;
            }
        }
    }

    /// <summary>
    /// WebView2 COM Control implementation for Clarion.
    /// Rich document viewer with printing, zoom, navigation, and search capabilities.
    /// </summary>
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    [Guid("ab2764ac-bc66-41bb-8bb6-53b46bd0e38e")]
    [ComSourceInterfaces(typeof(IDocumentViewerCOMControlEvents))]
    [ProgId("DocumentViewerCOM.DocumentViewerCOMControl")]
    public partial class DocumentViewerCOMControl : UserControl, IDocumentViewerCOMControl
    {
        #region Fields

        private WebView2 _webView;
        private DocumentViewerCOMHostObject _hostObject;
        private bool _isReady;
        private string _lastError;
        private string _currentSource;
        private bool _isInitialized;
        private int _zoomLevel;
        private int _currentPage;
        private int _totalPages;
        private bool _isSearchActive;
        private int _searchMatchCount;
        private int _currentSearchMatch;
        private string _currentSearchText;
        private string _pendingHtmlContent;
        private string _pendingFilePath;

        #endregion

        #region COM Event Delegates

        public delegate void ControlReadyDelegate();
        public delegate void ErrorOccurredDelegate(string errorMessage);
        public delegate void NavigationCompletedDelegate(string url, bool success);
        public delegate void NavigationStartingDelegate(string url);
        public delegate void DocumentLoadedDelegate();
        public delegate void ZoomChangedDelegate(int zoomLevel);
        public delegate void PageChangedDelegate(int currentPage, int totalPages);
        public delegate void SearchResultsChangedDelegate(int matchCount, int currentMatch);
        public delegate void PrintStartedDelegate();
        public delegate void PrintCompletedDelegate(bool success);

        #endregion

        #region COM Events

        public event ControlReadyDelegate ControlReady;
        public event ErrorOccurredDelegate ErrorOccurred;
        public event NavigationCompletedDelegate NavigationCompleted;
        public event NavigationStartingDelegate NavigationStarting;
        public event DocumentLoadedDelegate DocumentLoaded;
        public event ZoomChangedDelegate ZoomChanged;
        public event PageChangedDelegate PageChanged;
        public event SearchResultsChangedDelegate SearchResultsChanged;
        public event PrintStartedDelegate PrintStarted;
        public event PrintCompletedDelegate PrintCompleted;

        #endregion

        #region Constructor

        /// <summary>
        /// Constructor must be parameterless for COM.
        /// CRITICAL: DO NOT create child controls in constructor.
        /// </summary>
        public DocumentViewerCOMControl()
        {
            _isReady = false;
            _lastError = string.Empty;
            _currentSource = string.Empty;
            _isInitialized = false;
            _zoomLevel = 100;
            _currentPage = 1;
            _totalPages = 1;
            _isSearchActive = false;
            _searchMatchCount = 0;
            _currentSearchMatch = 0;
            _currentSearchText = string.Empty;

            Size = new Size(800, 600);
            DoubleBuffered = true;
        }

        /// <summary>
        /// Override OnHandleCreated to create WebView2 control.
        /// This is the ONLY safe place for Controls.Add() in COM controls.
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (!DesignMode && !_isInitialized)
            {
                BackColor = Color.White;
                InitializeWebView2Async();
            }
        }

        #endregion

        #region WebView2 Initialization

        private async void InitializeWebView2Async()
        {
            try
            {
                if (_isInitialized)
                    return;

                _isInitialized = true;

                _webView = new WebView2
                {
                    Dock = DockStyle.Fill
                };

                var env = await CoreWebView2Environment.CreateAsync(null, null, null);
                await _webView.EnsureCoreWebView2Async(env);

                // Configure WebView2 settings
                _webView.CoreWebView2.Settings.IsScriptEnabled = true;
                _webView.CoreWebView2.Settings.AreDefaultScriptDialogsEnabled = true;
                _webView.CoreWebView2.Settings.IsWebMessageEnabled = true;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = true;

                // Set up virtual host mapping for local content
                string wwwrootPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot");
                _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    "localapp.clarioncontrols",
                    wwwrootPath,
                    CoreWebView2HostResourceAccessKind.Allow);

                // Create and register host object
                _hostObject = new DocumentViewerCOMHostObject(this);
                _webView.CoreWebView2.AddHostObjectToScript("DocumentViewerCOMHost", _hostObject);

                // Wire up events
                _webView.CoreWebView2.NavigationStarting += CoreWebView2_NavigationStarting;
                _webView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
                _webView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;

                Controls.Add(_webView);

                _isReady = true;
                RaiseControlReady();

                // Navigate to the document viewer page
                _webView.CoreWebView2.Navigate("https://localapp.clarioncontrols/controls/documentviewercom/index.html");

                // Process any pending content
                if (!string.IsNullOrEmpty(_pendingHtmlContent))
                {
                    LoadHtml(_pendingHtmlContent);
                    _pendingHtmlContent = null;
                }
                else if (!string.IsNullOrEmpty(_pendingFilePath))
                {
                    LoadFile(_pendingFilePath);
                    _pendingFilePath = null;
                }
            }
            catch (Exception ex)
            {
                _lastError = $"WebView2 initialization failed: {ex.Message}";
                RaiseErrorOccurred(_lastError);
            }
        }

        #endregion

        #region WebView2 Event Handlers

        private void CoreWebView2_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            try
            {
                RaiseNavigationStarting(e.Uri ?? string.Empty);
            }
            catch { }
        }

        private void CoreWebView2_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            try
            {
                _currentSource = _webView.Source?.ToString() ?? string.Empty;
                RaiseNavigationCompleted(_currentSource, e.IsSuccess);

                if (!e.IsSuccess)
                {
                    _lastError = $"Navigation failed with status: {e.WebErrorStatus}";
                    RaiseErrorOccurred(_lastError);
                }
            }
            catch { }
        }

        private void CoreWebView2_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string message = e.TryGetWebMessageAsString();
                HandleWebMessage(message);
            }
            catch (Exception ex)
            {
                SetError($"WebMessage error: {ex.Message}");
            }
        }

        #endregion

        #region Message Handling

        private class WebMessage
        {
            public string type { get; set; }
            public string error { get; set; }
            public string data { get; set; }
            public int zoomLevel { get; set; }
            public int currentPage { get; set; }
            public int totalPages { get; set; }
            public int matchCount { get; set; }
            public int currentMatch { get; set; }
        }

        internal void HandleWebMessage(string message)
        {
            try
            {
                if (string.IsNullOrEmpty(message))
                    return;

                var msg = JsonConvert.DeserializeObject<WebMessage>(message);
                if (msg == null) return;

                switch (msg.type ?? string.Empty)
                {
                    case "ready":
                        RaiseDocumentLoaded();
                        break;

                    case "zoomChanged":
                        _zoomLevel = msg.zoomLevel;
                        RaiseZoomChanged(_zoomLevel);
                        break;

                    case "pageChanged":
                        _currentPage = msg.currentPage;
                        _totalPages = msg.totalPages;
                        RaisePageChanged(_currentPage, _totalPages);
                        break;

                    case "searchResults":
                        _searchMatchCount = msg.matchCount;
                        _currentSearchMatch = msg.currentMatch;
                        _isSearchActive = msg.matchCount > 0;
                        RaiseSearchResultsChanged(_searchMatchCount, _currentSearchMatch);
                        break;

                    case "printStarted":
                        RaisePrintStarted();
                        break;

                    case "printCompleted":
                        RaisePrintCompleted(true);
                        break;

                    case "error":
                        SetError(msg.error ?? "Unknown error");
                        break;
                }
            }
            catch (Exception ex)
            {
                SetError($"Message parse error: {ex.Message}");
            }
        }

        internal void HandleHostObjectMessage(string message)
        {
            try
            {
                HandleWebMessage(message);
            }
            catch (Exception ex)
            {
                SetError($"Host object message error: {ex.Message}");
            }
        }

        internal void OnZoomChangedFromJS(int zoomLevel)
        {
            _zoomLevel = zoomLevel;
            RaiseZoomChanged(zoomLevel);
        }

        internal void OnPageChangedFromJS(int currentPage, int totalPages)
        {
            _currentPage = currentPage;
            _totalPages = totalPages;
            RaisePageChanged(currentPage, totalPages);
        }

        internal void OnSearchResultsFromJS(int matchCount, int currentMatch)
        {
            _searchMatchCount = matchCount;
            _currentSearchMatch = currentMatch;
            _isSearchActive = matchCount > 0;
            RaiseSearchResultsChanged(matchCount, currentMatch);
        }

        internal void OnDocumentLoadedFromJS()
        {
            RaiseDocumentLoaded();
        }

        internal string GetControlData()
        {
            try
            {
                var data = new
                {
                    isReady = _isReady,
                    source = _currentSource,
                    zoomLevel = _zoomLevel,
                    currentPage = _currentPage,
                    totalPages = _totalPages,
                    isSearchActive = _isSearchActive,
                    searchMatchCount = _searchMatchCount,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                return JsonConvert.SerializeObject(data);
            }
            catch (Exception ex)
            {
                SetError($"GetControlData error: {ex.Message}");
                return "{}";
            }
        }

        #endregion

        #region IDocumentViewerCOMControl Properties

        [ComVisible(true)]
        [Description("Gets whether WebView2 is ready")]
        public bool IsReady
        {
            get { return _isReady; }
        }

        [ComVisible(true)]
        [Description("Gets the last error message")]
        public string LastError
        {
            get { return _lastError ?? string.Empty; }
        }

        [ComVisible(true)]
        [Description("Gets the current source URL")]
        public string Source
        {
            get { return _currentSource ?? string.Empty; }
        }

        [ComVisible(true)]
        [Description("Gets or sets the current zoom level")]
        public int ZoomLevel
        {
            get { return _zoomLevel; }
            set
            {
                if (value >= 10 && value <= 500)
                {
                    _zoomLevel = value;
                    ExecuteScript($"window.documentViewer && window.documentViewer.setZoom({value})");
                }
            }
        }

        [ComVisible(true)]
        [Description("Gets the current page number")]
        public int CurrentPage
        {
            get { return _currentPage; }
        }

        [ComVisible(true)]
        [Description("Gets the total number of pages")]
        public int TotalPages
        {
            get { return _totalPages; }
        }

        [ComVisible(true)]
        [Description("Gets whether a search is active")]
        public bool IsSearchActive
        {
            get { return _isSearchActive; }
        }

        [ComVisible(true)]
        [Description("Gets the number of search matches")]
        public int SearchMatchCount
        {
            get { return _searchMatchCount; }
        }

        #endregion

        #region Navigation Methods

        [ComVisible(true)]
        [Description("Navigate to a URL")]
        public void Navigate(string url)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (string.IsNullOrEmpty(url))
                {
                    SetError("URL cannot be empty");
                    return;
                }

                _webView.CoreWebView2.Navigate(url);
            }
            catch (Exception ex)
            {
                SetError($"Navigate error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Load HTML content directly")]
        public void LoadHtml(string htmlContent)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    _pendingHtmlContent = htmlContent;
                    return;
                }

                if (string.IsNullOrEmpty(htmlContent))
                {
                    SetError("HTML content cannot be empty");
                    return;
                }

                // Escape the HTML for JavaScript
                string escapedHtml = JsonConvert.SerializeObject(htmlContent);
                ExecuteScript($"window.documentViewer && window.documentViewer.loadHtml({escapedHtml})");
            }
            catch (Exception ex)
            {
                SetError($"LoadHtml error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Load HTML content from a file")]
        public void LoadFile(string filePath)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    _pendingFilePath = filePath;
                    return;
                }

                if (string.IsNullOrEmpty(filePath))
                {
                    SetError("File path cannot be empty");
                    return;
                }

                if (!File.Exists(filePath))
                {
                    SetError($"File not found: {filePath}");
                    return;
                }

                string htmlContent = File.ReadAllText(filePath, Encoding.UTF8);
                LoadHtml(htmlContent);
            }
            catch (Exception ex)
            {
                SetError($"LoadFile error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Refresh the current page")]
        public new void Refresh()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                _webView.CoreWebView2.Reload();
            }
            catch (Exception ex)
            {
                SetError($"Refresh error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Navigate back in history")]
        public void GoBack()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (_webView.CoreWebView2.CanGoBack)
                {
                    _webView.CoreWebView2.GoBack();
                }
            }
            catch (Exception ex)
            {
                SetError($"GoBack error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Navigate forward in history")]
        public void GoForward()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (_webView.CoreWebView2.CanGoForward)
                {
                    _webView.CoreWebView2.GoForward();
                }
            }
            catch (Exception ex)
            {
                SetError($"GoForward error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Check if back navigation is available")]
        public bool CanGoBack()
        {
            try
            {
                if (!_isReady || _webView == null)
                    return false;

                return _webView.CoreWebView2.CanGoBack;
            }
            catch
            {
                return false;
            }
        }

        [ComVisible(true)]
        [Description("Check if forward navigation is available")]
        public bool CanGoForward()
        {
            try
            {
                if (!_isReady || _webView == null)
                    return false;

                return _webView.CoreWebView2.CanGoForward;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Zoom Methods

        [ComVisible(true)]
        [Description("Zoom in")]
        public void ZoomIn()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.zoomIn()");
            }
            catch (Exception ex)
            {
                SetError($"ZoomIn error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Zoom out")]
        public void ZoomOut()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.zoomOut()");
            }
            catch (Exception ex)
            {
                SetError($"ZoomOut error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Reset zoom to 100%")]
        public void ZoomReset()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.zoomReset()");
            }
            catch (Exception ex)
            {
                SetError($"ZoomReset error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Fit document width to viewer")]
        public void FitToWidth()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.fitToWidth()");
            }
            catch (Exception ex)
            {
                SetError($"FitToWidth error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Fit entire page to viewer")]
        public void FitToPage()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.fitToPage()");
            }
            catch (Exception ex)
            {
                SetError($"FitToPage error: {ex.Message}");
            }
        }

        #endregion

        #region Page Navigation Methods

        [ComVisible(true)]
        [Description("Go to a specific page")]
        public void GoToPage(int pageNumber)
        {
            try
            {
                ExecuteScript($"window.documentViewer && window.documentViewer.goToPage({pageNumber})");
            }
            catch (Exception ex)
            {
                SetError($"GoToPage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Go to first page")]
        public void FirstPage()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.firstPage()");
            }
            catch (Exception ex)
            {
                SetError($"FirstPage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Go to last page")]
        public void LastPage()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.lastPage()");
            }
            catch (Exception ex)
            {
                SetError($"LastPage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Go to next page")]
        public void NextPage()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.nextPage()");
            }
            catch (Exception ex)
            {
                SetError($"NextPage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Go to previous page")]
        public void PreviousPage()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.previousPage()");
            }
            catch (Exception ex)
            {
                SetError($"PreviousPage error: {ex.Message}");
            }
        }

        #endregion

        #region Search Methods

        [ComVisible(true)]
        [Description("Search for text")]
        public void Search(string searchText)
        {
            try
            {
                if (string.IsNullOrEmpty(searchText))
                {
                    ClearSearch();
                    return;
                }

                _currentSearchText = searchText;
                string escapedText = JsonConvert.SerializeObject(searchText);
                ExecuteScript($"window.documentViewer && window.documentViewer.search({escapedText})");
            }
            catch (Exception ex)
            {
                SetError($"Search error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Find next occurrence")]
        public void FindNext()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.findNext()");
            }
            catch (Exception ex)
            {
                SetError($"FindNext error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Find previous occurrence")]
        public void FindPrevious()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.findPrevious()");
            }
            catch (Exception ex)
            {
                SetError($"FindPrevious error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Clear search")]
        public void ClearSearch()
        {
            try
            {
                _currentSearchText = string.Empty;
                _isSearchActive = false;
                _searchMatchCount = 0;
                _currentSearchMatch = 0;
                ExecuteScript("window.documentViewer && window.documentViewer.clearSearch()");
            }
            catch (Exception ex)
            {
                SetError($"ClearSearch error: {ex.Message}");
            }
        }

        #endregion

        #region Print Methods

        [ComVisible(true)]
        [Description("Print the document")]
        public void Print()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.print()");
            }
            catch (Exception ex)
            {
                SetError($"Print error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Print silently to default printer")]
        public void PrintSilent()
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                RaisePrintStarted();
                _webView.CoreWebView2.PrintAsync(null).ContinueWith(task =>
                {
                    if (task.Exception != null)
                    {
                        SetError($"Print error: {task.Exception.InnerException?.Message}");
                        RaisePrintCompleted(false);
                    }
                    else
                    {
                        RaisePrintCompleted(true);
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
            }
            catch (Exception ex)
            {
                SetError($"PrintSilent error: {ex.Message}");
                RaisePrintCompleted(false);
            }
        }

        [ComVisible(true)]
        [Description("Show print preview")]
        public void PrintPreview()
        {
            try
            {
                ExecuteScript("window.documentViewer && window.documentViewer.printPreview()");
            }
            catch (Exception ex)
            {
                SetError($"PrintPreview error: {ex.Message}");
            }
        }

        #endregion

        #region Utility Methods

        [ComVisible(true)]
        [Description("Execute JavaScript code")]
        public async void ExecuteScript(string script)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (string.IsNullOrEmpty(script))
                {
                    SetError("Script cannot be empty");
                    return;
                }

                await _webView.CoreWebView2.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                SetError($"ExecuteScript error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Post a message to JavaScript")]
        public void PostMessage(string message)
        {
            try
            {
                if (!_isReady || _webView == null)
                {
                    SetError("WebView2 not ready");
                    return;
                }

                if (string.IsNullOrEmpty(message))
                {
                    SetError("Message cannot be empty");
                    return;
                }

                _webView.CoreWebView2.PostWebMessageAsString(message);
            }
            catch (Exception ex)
            {
                SetError($"PostMessage error: {ex.Message}");
            }
        }

        [ComVisible(true)]
        [Description("Get document content as HTML")]
        public string GetHtmlContent()
        {
            // Note: This would require async execution and callback
            // For synchronous COM, we return cached content
            return string.Empty;
        }

        [ComVisible(true)]
        [Description("Get document content as text")]
        public string GetTextContent()
        {
            // Note: This would require async execution and callback
            // For synchronous COM, we return cached content
            return string.Empty;
        }

        [ComVisible(true)]
        [Description("Shows control name and version information")]
        public void About()
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                var name = assembly.GetName().Name;
                var version = assembly.GetName().Version;
                var versionStr = $"{version.Major}.{version.Minor}.{version.Build}";

                string webView2Version = "Not available";
                try
                {
                    webView2Version = CoreWebView2Environment.GetAvailableBrowserVersionString();
                }
                catch { }

                MessageBox.Show(
                    $"{name}\nVersion: {versionStr}\n\nRich Document Viewer with:\n- Printing\n- Zoom controls\n- Page navigation\n- Text search\n\nWebView2 Runtime: {webView2Version}",
                    "About DocumentViewerCOM",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch { }
        }

        #endregion

        #region Helper Methods

        internal void SetError(string error)
        {
            _lastError = error ?? string.Empty;
            RaiseErrorOccurred(_lastError);
        }

        #endregion

        #region Event Raising Methods

        private void RaiseControlReady()
        {
            if (ControlReady != null)
            {
                try { ControlReady(); } catch { }
            }
        }

        private void RaiseErrorOccurred(string errorMessage)
        {
            if (ErrorOccurred != null)
            {
                try { ErrorOccurred(errorMessage ?? string.Empty); } catch { }
            }
        }

        private void RaiseNavigationCompleted(string url, bool success)
        {
            if (NavigationCompleted != null)
            {
                try { NavigationCompleted(url ?? string.Empty, success); } catch { }
            }
        }

        private void RaiseNavigationStarting(string url)
        {
            if (NavigationStarting != null)
            {
                try { NavigationStarting(url ?? string.Empty); } catch { }
            }
        }

        private void RaiseDocumentLoaded()
        {
            if (DocumentLoaded != null)
            {
                try { DocumentLoaded(); } catch { }
            }
        }

        private void RaiseZoomChanged(int zoomLevel)
        {
            if (ZoomChanged != null)
            {
                try { ZoomChanged(zoomLevel); } catch { }
            }
        }

        private void RaisePageChanged(int currentPage, int totalPages)
        {
            if (PageChanged != null)
            {
                try { PageChanged(currentPage, totalPages); } catch { }
            }
        }

        private void RaiseSearchResultsChanged(int matchCount, int currentMatch)
        {
            if (SearchResultsChanged != null)
            {
                try { SearchResultsChanged(matchCount, currentMatch); } catch { }
            }
        }

        private void RaisePrintStarted()
        {
            if (PrintStarted != null)
            {
                try { PrintStarted(); } catch { }
            }
        }

        private void RaisePrintCompleted(bool success)
        {
            if (PrintCompleted != null)
            {
                try { PrintCompleted(success); } catch { }
            }
        }

        #endregion

        #region Cleanup

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_webView != null)
                {
                    _webView.Dispose();
                    _webView = null;
                }
            }

            base.Dispose(disposing);
        }

        #endregion
    }
}
