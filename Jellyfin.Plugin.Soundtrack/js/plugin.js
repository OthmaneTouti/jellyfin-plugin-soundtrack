/**
 * Soundtrack Finder — Jellyfin Plugin
 * Main entry point. Waits for Jellyfin's ApiClient, then sets up
 * DOM observers to inject the soundtrack button into the video player.
 */
(function () {
    'use strict';

    const PLUGIN_ID = 'soundtrack-finder';
    const POLL_INTERVAL_MS = 500;
    const LOG_PREFIX = '[SoundtrackFinder]';

    /** Current state */
    let currentItemId = null;
    let soundtrackData = null;
    let nowPlayingInterval = null;
    let panelVisible = false;
    let debounceTimer = null;

    // ───────────────────────────────────────────
    //  Initialization
    // ───────────────────────────────────────────

    function log(...args) {
        console.log(LOG_PREFIX, ...args);
    }

    function waitForApi() {
        if (typeof ApiClient === 'undefined' || !ApiClient.accessToken()) {
            setTimeout(waitForApi, POLL_INTERVAL_MS);
            return;
        }
        log('ApiClient ready, initializing plugin');
        init();
    }

    function init() {
        // Only use periodic polling — no MutationObserver on body at all.
        // MutationObserver with subtree:true on body causes performance
        // issues that break Jellyfin Enhanced and the core UI.
        setInterval(checkForPlayerOsd, 500);

        log('Plugin initialized');
    }

    // ───────────────────────────────────────────
    //  Detect Video Player OSD
    // ───────────────────────────────────────────

    function checkForPlayerOsd() {
        try {
            // Look for the video player OSD bottom bar (Jellyfin uses both class names)
            var osdBottom = document.querySelector('.videoOsdBottom-maincontrols') || document.querySelector('.videoOsdBottom');
            if (osdBottom && !document.querySelector('#soundtrack-btn')) {
                injectPlayerButton(osdBottom);
            }

            // Clean up if player is gone
            if (!document.querySelector('.videoOsdBottom-maincontrols') && !document.querySelector('.videoOsdBottom') && panelVisible) {
                closePanel();
            }
        } catch (e) {
            // Never let our plugin crash the page
            log('Error in checkForPlayerOsd:', e);
        }
    }

    // ───────────────────────────────────────────
    //  Player Button
    // ───────────────────────────────────────────

    function injectPlayerButton(osdBottom) {
        try {
            var btn = document.createElement('button');
            btn.id = 'soundtrack-btn';
            btn.className = 'autoSize paper-icon-button-light';
            btn.title = 'Soundtrack';
            btn.setAttribute('is', 'paper-icon-button-light');
            btn.innerHTML = '<span class="material-icons soundtrack-icon">album</span>';

            btn.addEventListener('click', function (e) {
                e.preventDefault();
                // Don't stopPropagation — let the OSD handle its own events
                togglePanel();
            });

            // Find the right place to insert — before the settings button
            var buttonsContainer = osdBottom.querySelector('.osdControls .btnVideoOsdSettings')
                || osdBottom.querySelector('.osdControls button:last-child');

            if (buttonsContainer && buttonsContainer.parentNode) {
                buttonsContainer.parentNode.insertBefore(btn, buttonsContainer);
            } else {
                // Fallback: just append to the OSD
                osdBottom.appendChild(btn);
            }

            log('Soundtrack button injected into player');
        } catch (e) {
            log('Error injecting button:', e);
        }
    }

    // ───────────────────────────────────────────
    //  Get Current Playing Item
    // ───────────────────────────────────────────

    function getCurrentItemId() {
        // Method 1: btnUserRating data-id attribute (most reliable in Jellyfin 10.11+)
        try {
            var ratingBtn = document.querySelector('.btnUserRating[data-id]');
            if (ratingBtn) {
                var dataId = ratingBtn.getAttribute('data-id');
                if (dataId) return dataId;
            }
        } catch (e) { /* ignore */ }

        // Method 2: Any OSD button with data-id
        try {
            var osdBtns = document.querySelectorAll('.videoOsdBottom button[data-id], .videoOsdBottom-maincontrols button[data-id]');
            for (var i = 0; i < osdBtns.length; i++) {
                var id = osdBtns[i].getAttribute('data-id');
                if (id) return id;
            }
        } catch (e) { /* ignore */ }

        // Method 3: URL parsing — handles both hash and path routing
        try {
            var fullUrl = window.location.hash + window.location.pathname + window.location.search;
            var match = fullUrl.match(/[?&#/]id=([a-f0-9-]+)/i);
            if (match) return match[1];
        } catch (e) { /* ignore */ }

        // Method 4: Look for item ID in the video element's src or currentSrc
        try {
            var videoEl = document.querySelector('video');
            if (videoEl) {
                var src = videoEl.currentSrc || videoEl.src || '';
                var idMatch = src.match(/Items\/([a-f0-9-]+)/i);
                if (idMatch) return idMatch[1];
                // Also try the source elements
                var sources = videoEl.querySelectorAll('source');
                for (var j = 0; j < sources.length; j++) {
                    var srcMatch = (sources[j].src || '').match(/Items\/([a-f0-9-]+)/i);
                    if (srcMatch) return srcMatch[1];
                }
            }
        } catch (e) { /* ignore */ }

        // Method 5: Try the now-playing bar images/links
        try {
            var npElements = document.querySelectorAll('.nowPlayingBar [data-id], .nowPlayingBar a[href]');
            for (var k = 0; k < npElements.length; k++) {
                var npId = npElements[k].getAttribute('data-id');
                if (npId) return npId;
                var href = npElements[k].getAttribute('href') || '';
                var hrefMatch = href.match(/id=([a-f0-9-]+)/i);
                if (hrefMatch) return hrefMatch[1];
            }
            // Fallback: check background image URLs
            var npImg = document.querySelector('.nowPlayingBar .nowPlayingImage');
            if (npImg) {
                var style = npImg.getAttribute('style') || '';
                var styleMatch = style.match(/Items\/([a-f0-9-]+)/i);
                if (styleMatch) return styleMatch[1];
            }
        } catch (e) { /* ignore */ }

        // Method 6: Try Jellyfin's legacy playback manager (older versions)
        try {
            var playbackMgr = window.Emby && window.Emby.PlaybackManager;
            if (playbackMgr) {
                var item = playbackMgr.currentItem();
                if (item && item.Id) return item.Id;
            }
        } catch (e) { /* ignore */ }

        return null;
    }

    function getCurrentPlaybackPosition() {
        try {
            var video = document.querySelector('video');
            if (video) return video.currentTime;
        } catch (e) { /* ignore */ }
        return 0;
    }

    // ───────────────────────────────────────────
    //  API Calls
    // ───────────────────────────────────────────

    async function fetchSoundtrack(itemId) {
        try {
            var response = await fetch('/Soundtrack/songs/' + itemId, {
                headers: {
                    'Authorization': 'MediaBrowser Token="' + ApiClient.accessToken() + '"'
                }
            });

            if (!response.ok) {
                log('API error:', response.status);
                return null;
            }

            return await response.json();
        } catch (err) {
            log('Failed to fetch soundtrack:', err);
            return null;
        }
    }

    async function fetchNowPlaying(itemId, position) {
        try {
            var response = await fetch(
                '/Soundtrack/nowplaying/' + itemId + '?position=' + position,
                {
                    headers: {
                        'Authorization': 'MediaBrowser Token="' + ApiClient.accessToken() + '"'
                    }
                }
            );

            if (!response.ok) return null;
            return await response.json();
        } catch (err) {
            return null;
        }
    }

    // ───────────────────────────────────────────
    //  Panel Toggle
    // ───────────────────────────────────────────

    async function togglePanel() {
        if (panelVisible) {
            closePanel();
            return;
        }

        var itemId = getCurrentItemId();
        if (!itemId) {
            log('Could not determine current playing item');
            showToast('Could not identify what is playing');
            return;
        }

        // Show loading state
        openPanel(null, true);

        currentItemId = itemId;
        soundtrackData = await fetchSoundtrack(itemId);
        renderPanel(soundtrackData);

        // Start now-playing polling
        startNowPlayingPoll();
    }

    // ───────────────────────────────────────────
    //  Panel UI
    // ───────────────────────────────────────────

    function openPanel(data, loading) {
        closePanel(); // Remove existing

        var panel = document.createElement('div');
        panel.id = 'soundtrack-panel';

        if (loading) {
            panel.innerHTML =
                '<div class="soundtrack-panel-header">' +
                    '<span class="soundtrack-panel-title">Soundtrack</span>' +
                    '<button class="soundtrack-panel-close paper-icon-button-light" title="Close">' +
                        '<span class="material-icons">close</span>' +
                    '</button>' +
                '</div>' +
                '<div class="soundtrack-panel-body">' +
                    '<div class="soundtrack-loading">' +
                        '<span class="material-icons soundtrack-spin">music_note</span>' +
                        '<p>Loading soundtrack...</p>' +
                    '</div>' +
                '</div>';
        }

        // Attach to body
        document.body.appendChild(panel);

        // Attach close handler
        var closeBtn = panel.querySelector('.soundtrack-panel-close');
        if (closeBtn) {
            closeBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                closePanel();
            });
        }

        // Trigger the slide-in animation after a frame
        requestAnimationFrame(function () {
            panel.classList.add('soundtrack-panel-open');
        });

        panelVisible = true;
    }

    function renderPanel(data) {
        var panel = document.querySelector('#soundtrack-panel');
        if (!panel) {
            openPanel();
            panel = document.querySelector('#soundtrack-panel');
        }

        if (!panel) return;

        var title = (data && data.title) || 'Unknown';
        var found = (data && data.found) || false;
        var songs = (data && data.songs) || [];

        var songsHtml = '';

        if (!found || songs.length === 0) {
            songsHtml =
                '<div class="soundtrack-empty">' +
                    '<span class="material-icons">music_off</span>' +
                    '<p>No soundtrack data available for this title.</p>' +
                    '<p class="soundtrack-hint">You can add soundtrack data by placing a JSON file in the plugin\'s data directory.</p>' +
                '</div>';
        } else {
            songsHtml = songs.map(function (song, index) {
                var timestamp = formatTimestamp(song.timestampStart);
                var year = song.year ? ' (' + song.year + ')' : '';
                var scene = song.sceneDescription
                    ? '<div class="soundtrack-scene">' + escapeHtml(song.sceneDescription) + '</div>'
                    : '';
                var seekableClass = song.timestampStart != null ? ' soundtrack-seekable' : '';
                var seekableData = song.timestampStart != null ? ' data-timestamp="' + song.timestampStart + '"' : '';

                return '<div class="soundtrack-song' + seekableClass + '" data-index="' + index + '" id="soundtrack-song-' + index + '"' + seekableData + '>' +
                        '<div class="soundtrack-song-number">' + (index + 1) + '</div>' +
                        '<div class="soundtrack-song-info">' +
                            '<div class="soundtrack-song-title">' + escapeHtml(song.title) + '</div>' +
                            '<div class="soundtrack-song-artist">' + escapeHtml(song.artist) + escapeHtml(year) + '</div>' +
                            scene +
                        '</div>' +
                        '<div class="soundtrack-song-time">' + timestamp + '</div>' +
                    '</div>';
            }).join('');
        }

        panel.innerHTML =
            '<div class="soundtrack-panel-header">' +
                '<div>' +
                    '<span class="soundtrack-panel-title">Soundtrack</span>' +
                    '<span class="soundtrack-panel-subtitle">' + escapeHtml(title) + '</span>' +
                '</div>' +
                '<button class="soundtrack-panel-close paper-icon-button-light" title="Close">' +
                    '<span class="material-icons">close</span>' +
                '</button>' +
            '</div>' +
            '<div class="soundtrack-now-playing" id="soundtrack-now-playing" style="display: none;">' +
                '<span class="material-icons">equalizer</span>' +
                '<span class="soundtrack-now-playing-text">Now Playing</span>' +
                '<span class="soundtrack-now-playing-song" id="soundtrack-np-song"></span>' +
            '</div>' +
            '<div class="soundtrack-panel-body">' +
                '<div class="soundtrack-song-count">' + songs.length + ' song' + (songs.length !== 1 ? 's' : '') + '</div>' +
                '<div class="soundtrack-song-list">' +
                    songsHtml +
                '</div>' +
            '</div>';

        // Attach event handlers
        var closeBtn = panel.querySelector('.soundtrack-panel-close');
        if (closeBtn) {
            closeBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                closePanel();
            });
        }

        // Click-to-seek handlers
        var seekables = panel.querySelectorAll('.soundtrack-seekable');
        for (var i = 0; i < seekables.length; i++) {
            seekables[i].addEventListener('click', function () {
                var ts = parseFloat(this.dataset.timestamp);
                if (!isNaN(ts)) {
                    seekTo(ts);
                }
            });
        }
    }

    function closePanel() {
        var panel = document.querySelector('#soundtrack-panel');
        if (panel) {
            panel.classList.remove('soundtrack-panel-open');
            setTimeout(function () {
                if (panel.parentNode) {
                    panel.parentNode.removeChild(panel);
                }
            }, 300);
        }

        panelVisible = false;
        stopNowPlayingPoll();
    }

    // ───────────────────────────────────────────
    //  Now Playing Polling
    // ───────────────────────────────────────────

    function startNowPlayingPoll() {
        stopNowPlayingPoll();

        nowPlayingInterval = setInterval(async function () {
            if (!currentItemId || !panelVisible) {
                stopNowPlayingPoll();
                return;
            }

            var position = getCurrentPlaybackPosition();
            var np = await fetchNowPlaying(currentItemId, position);

            updateNowPlayingUI(np);
        }, 3000);
    }

    function stopNowPlayingPoll() {
        if (nowPlayingInterval) {
            clearInterval(nowPlayingInterval);
            nowPlayingInterval = null;
        }
    }

    function updateNowPlayingUI(np) {
        var npBar = document.querySelector('#soundtrack-now-playing');
        var npSong = document.querySelector('#soundtrack-np-song');

        if (!npBar || !npSong) return;

        // Remove previous highlights
        var actives = document.querySelectorAll('.soundtrack-song-active');
        for (var i = 0; i < actives.length; i++) {
            actives[i].classList.remove('soundtrack-song-active');
        }

        if (np && np.found && np.song) {
            npBar.style.display = 'flex';
            npSong.textContent = np.song.title + ' — ' + np.song.artist;

            // Highlight the current song in the list
            if (np.index != null) {
                var songEl = document.querySelector('#soundtrack-song-' + np.index);
                if (songEl) {
                    songEl.classList.add('soundtrack-song-active');
                    // Scroll into view if needed
                    songEl.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }
            }
        } else {
            npBar.style.display = 'none';
            npSong.textContent = '';
        }
    }

    // ───────────────────────────────────────────
    //  Utilities
    // ───────────────────────────────────────────

    function seekTo(seconds) {
        try {
            var video = document.querySelector('video');
            if (video) {
                video.currentTime = seconds;
                log('Seeked to', seconds, 'seconds');
            }
        } catch (e) {
            log('Failed to seek:', e);
        }
    }

    function formatTimestamp(seconds) {
        if (seconds == null) return '';
        var h = Math.floor(seconds / 3600);
        var m = Math.floor((seconds % 3600) / 60);
        var s = Math.floor(seconds % 60);
        if (h > 0) {
            return h + ':' + pad(m) + ':' + pad(s);
        }
        return m + ':' + pad(s);
    }

    function pad(n) {
        return n < 10 ? '0' + n : '' + n;
    }

    function escapeHtml(str) {
        if (!str) return '';
        var div = document.createElement('div');
        div.textContent = str;
        return div.innerHTML;
    }

    function showToast(message) {
        var toast = document.createElement('div');
        toast.className = 'soundtrack-toast';
        toast.textContent = message;
        document.body.appendChild(toast);
        setTimeout(function () {
            toast.classList.add('soundtrack-toast-show');
        }, 10);
        setTimeout(function () {
            toast.classList.remove('soundtrack-toast-show');
            setTimeout(function () {
                if (toast.parentNode) {
                    toast.parentNode.removeChild(toast);
                }
            }, 300);
        }, 3000);
    }

    // ───────────────────────────────────────────
    //  Start
    // ───────────────────────────────────────────

    log('Waiting for ApiClient...');
    waitForApi();

})();
