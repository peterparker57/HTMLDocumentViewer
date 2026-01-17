using System;
using System.Runtime.InteropServices;

namespace DocumentViewerCOM
{
    /// <summary>
    /// COM event interface for the DocumentViewerCOM Control.
    /// This defines all events that can be fired to Clarion.
    /// </summary>
    [ComVisible(true)]
    [InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    [Guid("42dafde5-d122-4563-9e27-dc9c5ba24baf")]
    public interface IDocumentViewerCOMControlEvents
    {
        /// <summary>
        /// Fired when WebView2 is fully initialized and ready for use.
        /// </summary>
        [DispId(1)]
        void ControlReady();

        /// <summary>
        /// Fired when an error occurs.
        /// </summary>
        /// <param name="errorMessage">Description of the error</param>
        [DispId(2)]
        void ErrorOccurred(string errorMessage);

        /// <summary>
        /// Fired when navigation completes.
        /// </summary>
        /// <param name="url">The URL that was navigated to</param>
        /// <param name="success">Whether navigation succeeded</param>
        [DispId(3)]
        void NavigationCompleted(string url, bool success);

        /// <summary>
        /// Fired when navigation starts.
        /// </summary>
        /// <param name="url">The URL being navigated to</param>
        [DispId(4)]
        void NavigationStarting(string url);

        /// <summary>
        /// Fired when the document has finished loading.
        /// </summary>
        [DispId(5)]
        void DocumentLoaded();

        /// <summary>
        /// Fired when the zoom level changes.
        /// </summary>
        /// <param name="zoomLevel">The new zoom level (percentage)</param>
        [DispId(6)]
        void ZoomChanged(int zoomLevel);

        /// <summary>
        /// Fired when the current page changes.
        /// </summary>
        /// <param name="currentPage">The current page number (1-based)</param>
        /// <param name="totalPages">The total number of pages</param>
        [DispId(7)]
        void PageChanged(int currentPage, int totalPages);

        /// <summary>
        /// Fired when search results are found.
        /// </summary>
        /// <param name="matchCount">The number of matches found</param>
        /// <param name="currentMatch">The current match index (1-based)</param>
        [DispId(8)]
        void SearchResultsChanged(int matchCount, int currentMatch);

        /// <summary>
        /// Fired when print operation starts.
        /// </summary>
        [DispId(9)]
        void PrintStarted();

        /// <summary>
        /// Fired when print operation completes.
        /// </summary>
        /// <param name="success">Whether printing succeeded</param>
        [DispId(10)]
        void PrintCompleted(bool success);
    }
}
