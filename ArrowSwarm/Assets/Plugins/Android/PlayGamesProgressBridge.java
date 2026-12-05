package com.farzetkigames.arrowswarm.progress;

import android.app.Activity;
import android.content.pm.PackageManager;
import android.os.Bundle;
import android.util.Log;

import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayGamesSdk;
import com.google.android.gms.games.SnapshotsClient;
import com.google.android.gms.games.snapshot.Snapshot;
import com.google.android.gms.games.snapshot.SnapshotMetadataChange;
import com.google.android.gms.tasks.Task;

import java.nio.charset.StandardCharsets;

/** Opens one Play Games save and preserves both copies when Google reports a conflict. */
public final class PlayGamesProgressBridge {
    private static final String TAG = "ArrowSwarmProgress";
    private static final String PROJECT_ID = "com.google.android.gms.games.APP_ID";
    private static final String SLOT = "arrowswarm-campaign-v1";
    private static boolean initialized;

    private PlayGamesProgressBridge() {}

    public static Operation open(Activity activity, String expectedOwner) {
        Operation operation = new Operation(activity);
        activity.runOnUiThread(() -> operation.start(expectedOwner));
        return operation;
    }

    public static final class Operation {
        // Status is written on the Android main thread and read by Unity's player thread.
        private static final int PENDING = 0, READY = 1, CONFLICT = 2, DONE = 3, FAILED = 4, DISABLED = 5, ANOTHER_PROFILE = 6;
        private final Activity activity;
        private volatile int status = PENDING;
        private boolean closed;
        private SnapshotsClient snapshots;
        private Snapshot opened;
        private SnapshotsClient.SnapshotConflict conflict;
        private String owner, data, otherData;

        private Operation(Activity activity) { this.activity = activity; }

        public int getStatus() { return status; }
        public String getOwner() { return owner; }
        public String getData() { return data; }
        public String getOtherData() { return otherData; }

        private void start(String expectedOwner) {
            if (closed) return;
            try {
                Bundle metadata = activity.getPackageManager()
                    .getApplicationInfo(activity.getPackageName(), PackageManager.GET_META_DATA).metaData;
                String project = metadata == null ? "0" : String.valueOf(metadata.get(PROJECT_ID)).trim();
                if (!project.matches("[1-9][0-9]*")) {
                    status = DISABLED;
                    return;
                }

                if (!initialized) {
                    PlayGamesSdk.initialize(activity);
                    initialized = true;
                }
                PlayGames.getGamesSignInClient(activity).isAuthenticated().addOnCompleteListener(signIn -> {
                    if (closed) return;
                    if (!signIn.isSuccessful() || !signIn.getResult().isAuthenticated()) {
                        fail(null);
                        return;
                    }
                    PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(player -> {
                        if (closed) return;
                        if (!player.isSuccessful()) {
                            fail(player.getException());
                            return;
                        }
                        owner = player.getResult().getPlayerId();
                        if (owner == null || owner.isEmpty() ||
                            (expectedOwner != null && !expectedOwner.isEmpty() && !owner.equals(expectedOwner))) {
                            status = ANOTHER_PROFILE;
                            return;
                        }
                        snapshots = PlayGames.getSnapshotsClient(activity);
                        snapshots.open(SLOT, true, SnapshotsClient.RESOLUTION_POLICY_MANUAL)
                            .addOnCompleteListener(this::accept);
                    });
                });
            } catch (Exception error) {
                fail(error);
            }
        }

        private void accept(Task<SnapshotsClient.DataOrConflict<Snapshot>> task) {
            if (!task.isSuccessful()) {
                if (!closed) fail(task.getException());
                return;
            }
            try {
                SnapshotsClient.DataOrConflict<Snapshot> result = task.getResult();
                if (result.isConflict()) {
                    conflict = result.getConflict();
                    if (closed) { disposeSnapshots(); return; }
                    data = read(conflict.getSnapshot());
                    otherData = read(conflict.getConflictingSnapshot());
                    status = CONFLICT;
                } else {
                    opened = result.getData();
                    if (closed) { disposeSnapshots(); return; }
                    data = read(opened);
                    otherData = "";
                    status = READY;
                }
            } catch (Exception error) {
                fail(error);
            }
        }

        public void write(String merged) {
            int action = status;
            if (action != READY && action != CONFLICT) return;
            status = PENDING;
            activity.runOnUiThread(() -> {
                if (closed) return;
                try {
                    PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(player -> {
                        if (closed) return;
                        if (!player.isSuccessful() || !owner.equals(player.getResult().getPlayerId())) {
                            fail(player.getException());
                            return;
                        }
                        writeCurrent(action, merged);
                    });
                } catch (Exception error) {
                    fail(error);
                }
            });
        }

        private void writeCurrent(int action, String merged) {
            try {
                byte[] bytes = merged.getBytes(StandardCharsets.UTF_8);
                SnapshotMetadataChange metadata = new SnapshotMetadataChange.Builder()
                    .setDescription("Arrow Swarm").build();
                if (action == CONFLICT) {
                    SnapshotsClient.SnapshotConflict previous = conflict;
                    if (!previous.getResolutionSnapshotContents().writeBytes(bytes))
                        throw new IllegalStateException("Could not write conflict resolution.");
                    Task<SnapshotsClient.DataOrConflict<Snapshot>> task = snapshots.resolveConflict(
                        previous.getConflictId(), previous.getSnapshot().getMetadata().getSnapshotId(),
                        metadata, previous.getResolutionSnapshotContents());
                    disposeSnapshots();
                    task.addOnCompleteListener(this::accept);
                } else {
                    if (!opened.getSnapshotContents().writeBytes(bytes))
                        throw new IllegalStateException("Could not write campaign save.");
                    Task<?> task = snapshots.commitAndClose(opened, metadata);
                    opened = null;
                    task.addOnCompleteListener(result -> {
                        if (closed) return;
                        if (result.isSuccessful()) status = DONE;
                        else fail(result.getException());
                    });
                }
            } catch (Exception error) {
                fail(error);
            }
        }

        public void close() {
            activity.runOnUiThread(() -> {
                closed = true;
                disposeSnapshots();
            });
        }

        private void disposeSnapshots() {
            if (opened != null) discard(opened);
            if (conflict != null) {
                discard(conflict.getSnapshot());
                discard(conflict.getConflictingSnapshot());
            }
            opened = null;
            conflict = null;
        }

        private void discard(Snapshot snapshot) {
            if (snapshot == null) return;
            try { snapshots.discardAndClose(snapshot); }
            catch (IllegalStateException ignored) { /* Already closed by Play Games. */ }
        }

        private void fail(Exception error) {
            disposeSnapshots();
            if (error != null) Log.w(TAG, "Campaign snapshot unavailable: " + error.getClass().getSimpleName());
            status = FAILED;
        }

        private String read(Snapshot snapshot) throws java.io.IOException {
            return new String(snapshot.getSnapshotContents().readFully(), StandardCharsets.UTF_8);
        }
    }
}
