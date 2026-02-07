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
        // Observe DOM for video player appearance
        const observer = new MutationObserver(onDomMutation);
        observer.observe(document.body, { childList: true, subtree: true });

        // Also check immediately in case the player is already open
        onDomMutation();

        log('Plugin initialized');
    }

    // ───────────────────────────────────────────
    //  DOM Observation — Detect Video Player
    // ───────────────────────────────────────────

    function onDomMutation() {
        // Look for the video player OSD bottom bar
        const osdBottom = document.querySelector('.videoOsdBottom');
        if (osdBottom && !document.querySelector('#soundtrack-btn')) {
            injectPlayerButton(osdBottom);
        }

        // Clean up if player is gone
        if (!document.querySelector('.videoOsdBottom') && panelVisible) {
            closePanel();
        }
    }

    // ───────────────────────────────────────────
    //  Player Button
    // ───────────────────────────────────────────

    function injectPlayerButton(osdBottom) {
        const btn = document.createElement('button');
        btn.id = 'soundtrack-btn';
        btn.className = 'autoSize paper-icon-button-light';
        btn.title = 'Soundtrack';
        btn.setAttribute('is', 'paper-icon-button-light');
        btn.innerHTML = '<span class="material-icons soundtrack-icon">music_note</span>';

        btn.addEventListener('click', function (e) {
            e.preventDefault();
            e.stopPropagation();
            togglePanel();
        });

        // Find the right place to insert — before the settings button
        const buttonsContainer = osdBottom.querySelector('.osdControls .btnVideoOsdSettings')
            || osdBottom.querySelector('.osdControls button:last-child');

        if (buttonsContainer && buttonsContainer.parentNode) {
            buttonsContainer.parentNode.insertBefore(btn, buttonsContainer);
        } else {
            // Fallback: just append to the OSD
            osdBottom.appendChild(btn);
        }

        log('Soundtrack button injected into player');
    }

    // ───────────────────────────────────────────
    //  Get Current Playing Item
    // ───────────────────────────────────────────

    function getCurrentItemId() {
        // Method 1: Try Jellyfin's playback manager
        try {
            const playbackMgr = window.Emby && window.Emby.PlaybackManager;
            if (playbackMgr) {
                const item = playbackMgr.currentItem();
                if (item && item.Id) return item.Id;
            }
        } catch (e) { /* ignore */ }

        // Method 2: URL hash parsing
        try {
            const hash = window.location.hash || '';
            // Pattern: #/video?id=XXXXX or #/details?id=XXXXX
            const match = hash.match(/[?&]id=([a-f0-9-]+)/i);
            if (match) return match[1];
        } catch (e) { /* ignore */ }

        // Method 3: Look for item ID in the video player's data attributes
        try {
            const videoEl = document.querySelector('video');
            if (videoEl) {
                const src = videoEl.src || '';
                const idMatch = src.match(/Items\/([a-f0-9-]+)/i);
                if (idMatch) return idMatch[1];
            }
        } catch (e) { /* ignore */ }

        // Method 4: Try the now-playing bar's data
        try {
            const npInfo = document.querySelector('.nowPlayingBar .nowPlayingImage');
            if (npInfo) {
                const style = npInfo.getAttribute('style') || '';
                const idMatch = style.match(/Items\/([a-f0-9-]+)/i);
                if (idMatch) return idMatch[1];
            }
        } catch (e) { /* ignore */ }

        return null;
    }

    function getCurrentPlaybackPosition() {
        try {
            const video = document.querySelector('video');
            if (video) return video.currentTime;
        } catch (e) { /* ignore */ }
        return 0;
    }

    // ───────────────────────────────────────────
    //  API Calls
    // ───────────────────────────────────────────

    async function fetchSoundtrack(itemId) {
        try {
            const response = await fetch('/Soundtrack/songs/' + itemId, {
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
            const response = await fetch(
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

        const itemId = getCurrentItemId();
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

        const panel = document.createElement('div');
        panel.id = 'soundtrack-panel';
        panel.className = 'soundtrack-panel soundtrack-panel-open';

        if (loading) {
            panel.innerHTML = `
                <div class="soundtrack-panel-header">
                    <span class="soundtrack-panel-title">Soundtrack</span>
                    <button class="soundtrack-panel-close paper-icon-button-light" title="Close">
                        <span class="material-icons">close</span>
                    </button>
                </div>
                <div class="soundtrack-panel-body">
                    <div class="soundtrack-loading">
                        <span class="material-icons soundtrack-spin">music_note</span>
                        <p>Loading soundtrack...</p>
                    </div>
                </div>
            `;
        }

        // Attach close handler
        document.body.appendChild(panel);
        panel.querySelector('.soundtrack-panel-close')?.addEventListener('click', closePanel);

        panelVisible = true;

        // Prevent clicks from closing video OSD
        panel.addEventListener('click', function (e) {
            e.stopPropagation();
        });
    }

    function renderPanel(data) {
        const panel = document.querySelector('#soundtrack-panel');
        if (!panel) {
            openPanel();
        }

        const target = document.querySelector('#soundtrack-panel');
        if (!target) return;

        const title = data?.title || 'Unknown';
        const found = data?.found || false;
        const songs = data?.songs || [];

        let songsHtml = '';

        if (!found || songs.length === 0) {
            songsHtml = `
                <div class="soundtrack-empty">
                    <span class="material-icons">music_off</span>
                    <p>No soundtrack data available for this title.</p>
                    <p class="soundtrack-hint">You can add soundtrack data by placing a JSON file in the plugin's data directory.</p>
                </div>
            `;
        } else {
            songsHtml = songs.map(function (song, index) {
                const timestamp = formatTimestamp(song.timestampStart);
                const year = song.year ? ' (' + song.year + ')' : '';
                const scene = song.sceneDescription
                    ? '<div class="soundtrack-scene">' + escapeHtml(song.sceneDescription) + '</div>'
                    : '';
                const seekable = song.timestampStart != null
                    ? ' soundtrack-seekable" data-timestamp="' + song.timestampStart
                    : '';

                return `
                    <div class="soundtrack-song${seekable}" data-index="${index}" id="soundtrack-song-${index}">
                        <div class="soundtrack-song-number">${index + 1}</div>
                        <div class="soundtrack-song-info">
                            <div class="soundtrack-song-title">${escapeHtml(song.title)}</div>
                            <div class="soundtrack-song-artist">${escapeHtml(song.artist)}${escapeHtml(year)}</div>
                            ${scene}
                        </div>
                        <div class="soundtrack-song-time">${timestamp}</div>
                    </div>
                `;
            }).join('');
        }

        target.innerHTML = `
            <div class="soundtrack-panel-header">
                <div>
                    <span class="soundtrack-panel-title">Soundtrack</span>
                    <span class="soundtrack-panel-subtitle">${escapeHtml(title)}</span>
                </div>
                <button class="soundtrack-panel-close paper-icon-button-light" title="Close">
                    <span class="material-icons">close</span>
                </button>
            </div>
            <div class="soundtrack-now-playing" id="soundtrack-now-playing" style="display: none;">
                <span class="material-icons">equalizer</span>
                <span class="soundtrack-now-playing-text">Now Playing</span>
                <span class="soundtrack-now-playing-song" id="soundtrack-np-song"></span>
            </div>
            <div class="soundtrack-panel-body">
                <div class="soundtrack-song-count">${songs.length} song${songs.length !== 1 ? 's' : ''}</div>
                <div class="soundtrack-song-list">
                    ${songsHtml}
                </div>
            </div>
        `;

        // Attach event handlers
        target.querySelector('.soundtrack-panel-close')?.addEventListener('click', closePanel);

        // Click-to-seek handlers
        target.querySelectorAll('.soundtrack-seekable').forEach(function (el) {
            el.addEventListener('click', function () {
                const ts = parseFloat(this.dataset.timestamp);
                if (!isNaN(ts)) {
                    seekTo(ts);
                }
            });
        });

        // Prevent video OSD from closing
        target.addEventListener('click', function (e) {
            e.stopPropagation();
        });
    }

    function closePanel() {
        const panel = document.querySelector('#soundtrack-panel');
        if (panel) {
            panel.classList.remove('soundtrack-panel-open');
            setTimeout(function () { panel.remove(); }, 300);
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

            const position = getCurrentPlaybackPosition();
            const np = await fetchNowPlaying(currentItemId, position);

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
        const npBar = document.querySelector('#soundtrack-now-playing');
        const npSong = document.querySelector('#soundtrack-np-song');

        if (!npBar || !npSong) return;

        // Remove previous highlights
        document.querySelectorAll('.soundtrack-song-active').forEach(function (el) {
            el.classList.remove('soundtrack-song-active');
        });

        if (np && np.found && np.song) {
            npBar.style.display = 'flex';
            npSong.textContent = np.song.title + ' — ' + np.song.artist;

            // Highlight the current song in the list
            if (np.index != null) {
                const songEl = document.querySelector('#soundtrack-song-' + np.index);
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
            const video = document.querySelector('video');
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
            setTimeout(function () { toast.remove(); }, 300);
        }, 3000);
    }

    // ───────────────────────────────────────────
    //  Start
    // ───────────────────────────────────────────

    log('Waiting for ApiClient...');
    waitForApi();

})();
