mergeInto(LibraryManager.library, {
  // Files written to persistentDataPath live in memory until they are flushed to IndexedDB.
  SyncFilesToBrowser: function () {
    FS.syncfs(false, function (err) {
      if (err) console.warn("Saving to browser storage failed: " + err);
    });
  }
});
