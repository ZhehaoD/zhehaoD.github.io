mergeInto(LibraryManager.library, {
  StudioPlayerReady: function () {
    document.dispatchEvent(new Event('studio-player-ready'));
  }
});
