using System;
using System.Runtime.InteropServices;

namespace DocumentViewerCOM
{
    /// <summary>
    /// Main COM interface for the DocumentViewerCOM Control.
    /// Rich document viewer with printing, zoom, navigation, and search capabilities.
    /// </summary>
    [ComVisible(true)]
    [Guid("9d993ce0-4eb8-407d-938e-7d05e9e56efe")]
    [InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IDocumentViewerCOMControl
    {
        #region Properties

        /// <summary>
        /// Gets whether WebView2 is fully initialized and ready.
        /// </summary>
        [DispId(1)]
        bool IsReady { get; }

        /// <summary>
        /// Gets the last error message.
        /// </summary>
        [DispId(2)]
        string LastError { get; }

        /// <summary>
        /// Gets the current source URL or content identifier.
        /// </summary>
        [DispId(3)]
        string Source { get; }

        /// <summary>
        /// Gets or sets the current zoom level (percentage, e.g., 100 = 100%).
        /// </summary>
        [DispId(4)]
        int ZoomLevel { get; set; }

        /// <summary>
        /// Gets the current page number (1-based).
        /// </summary>
        [DispId(5)]
        int CurrentPage { get; }

        /// <summary>
        /// Gets the total number of pages in the document.
        /// </summary>
        [DispId(6)]
        int TotalPages { get; }

        /// <summary>
        /// Gets whether a search is currently active.
        /// </summary>
        [DispId(7)]
        bool IsSearchActive { get; }

        /// <summary>
        /// Gets the number of search matches found.
        /// </summary>
        [DispId(8)]
        int SearchMatchCount { get; }

        #endregion

        #region Navigation Methods

        /// <summary>
        /// Navigate to a URL.
        /// </summary>
        /// <param name="url">The URL to navigate to</param>
        [DispId(10)]
        void Navigate(string url);

        /// <summary>
        /// Load HTML content directly from a string.
        /// </summary>
        /// <param name="htmlContent">The HTML content to display</param>
        [DispId(11)]
        void LoadHtml(string htmlContent);

        /// <summary>
        /// Load HTML content from a local file path.
        /// </summary>
        /// <param name="filePath">The path to the HTML file</param>
        [DispId(12)]
        void LoadFile(string filePath);

        /// <summary>
        /// Refresh the current page.
        /// </summary>
        [DispId(13)]
        void Refresh();

        /// <summary>
        /// Navigate back in history.
        /// </summary>
        [DispId(14)]
        void GoBack();

        /// <summary>
        /// Navigate forward in history.
        /// </summary>
        [DispId(15)]
        void GoForward();

        /// <summary>
        /// Check if back navigation is available.
        /// </summary>
        [DispId(16)]
        bool CanGoBack();

        /// <summary>
        /// Check if forward navigation is available.
        /// </summary>
        [DispId(17)]
        bool CanGoForward();

        #endregion

        #region Zoom Methods

        /// <summary>
        /// Zoom in by a specified increment (default 10%).
        /// </summary>
        [DispId(20)]
        void ZoomIn();

        /// <summary>
        /// Zoom out by a specified increment (default 10%).
        /// </summary>
        [DispId(21)]
        void ZoomOut();

        /// <summary>
        /// Reset zoom to 100%.
        /// </summary>
        [DispId(22)]
        void ZoomReset();

        /// <summary>
        /// Fit document width to the viewer width.
        /// </summary>
        [DispId(23)]
        void FitToWidth();

        /// <summary>
        /// Fit entire page to the viewer.
        /// </summary>
        [DispId(24)]
        void FitToPage();

        #endregion

        #region Page Navigation Methods

        /// <summary>
        /// Go to a specific page number.
        /// </summary>
        /// <param name="pageNumber">The page number to navigate to (1-based)</param>
        [DispId(30)]
        void GoToPage(int pageNumber);

        /// <summary>
        /// Go to the first page.
        /// </summary>
        [DispId(31)]
        void FirstPage();

        /// <summary>
        /// Go to the last page.
        /// </summary>
        [DispId(32)]
        void LastPage();

        /// <summary>
        /// Go to the next page.
        /// </summary>
        [DispId(33)]
        void NextPage();

        /// <summary>
        /// Go to the previous page.
        /// </summary>
        [DispId(34)]
        void PreviousPage();

        #endregion

        #region Search Methods

        /// <summary>
        /// Start a search for the specified text.
        /// </summary>
        /// <param name="searchText">The text to search for</param>
        [DispId(40)]
        void Search(string searchText);

        /// <summary>
        /// Find the next occurrence of the search text.
        /// </summary>
        [DispId(41)]
        void FindNext();

        /// <summary>
        /// Find the previous occurrence of the search text.
        /// </summary>
        [DispId(42)]
        void FindPrevious();

        /// <summary>
        /// Clear the current search and highlights.
        /// </summary>
        [DispId(43)]
        void ClearSearch();

        #endregion

        #region Print Methods

        /// <summary>
        /// Print the current document using the system print dialog.
        /// </summary>
        [DispId(50)]
        void Print();

        /// <summary>
        /// Print the current document silently to the default printer.
        /// </summary>
        [DispId(51)]
        void PrintSilent();

        /// <summary>
        /// Show print preview.
        /// </summary>
        [DispId(52)]
        void PrintPreview();

        #endregion

        #region Utility Methods

        /// <summary>
        /// Execute JavaScript code in the current page.
        /// </summary>
        /// <param name="script">The JavaScript code to execute</param>
        [DispId(60)]
        void ExecuteScript(string script);

        /// <summary>
        /// Post a message to JavaScript.
        /// JavaScript can receive via: window.chrome.webview.addEventListener('message', handler)
        /// </summary>
        /// <param name="message">The message to send (string or JSON)</param>
        [DispId(61)]
        void PostMessage(string message);

        /// <summary>
        /// Get the current document content as HTML.
        /// </summary>
        [DispId(62)]
        string GetHtmlContent();

        /// <summary>
        /// Get the current document content as plain text.
        /// </summary>
        [DispId(63)]
        string GetTextContent();

        /// <summary>
        /// Displays control name and version information in a MessageBox.
        /// </summary>
        [DispId(64)]
        void About();

        #endregion
    }
}
