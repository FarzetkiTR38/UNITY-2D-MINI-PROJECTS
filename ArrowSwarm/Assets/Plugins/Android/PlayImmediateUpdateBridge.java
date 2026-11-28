package com.farzetkigames.arrowswarm.update;

import android.app.Activity;
import android.util.Log;

import com.google.android.play.core.appupdate.AppUpdateInfo;
import com.google.android.play.core.appupdate.AppUpdateManager;
import com.google.android.play.core.appupdate.AppUpdateManagerFactory;
import com.google.android.play.core.appupdate.AppUpdateOptions;
import com.google.android.play.core.install.model.AppUpdateType;
import com.google.android.play.core.install.model.UpdateAvailability;

/**
 * Lightweight Android bridge for Google Play In-App Updates (Immediate mode).
 * Uses Play In-App Updates 2.1.0 startUpdateFlow(Task<Integer>), which works
 * cleanly with Unity 6 GameActivity without requiring custom Activity subclasses.
 */
public final class PlayImmediateUpdateBridge {
    private static final String TAG = "ArrowSwarmUpdate";

    private static AppUpdateManager sAppUpdateManager;
    private static boolean sIsCheckOrFlowActive;

    private PlayImmediateUpdateBridge() {
    }

    public interface UpdateCallback {
        void onNoUpdateRequired(String reason);
        void onUpdateFlowStarted();
        void onUpdateCancelledOrFailed(int resultCode, String message);
    }

    public static void checkAndStartImmediateUpdate(final Activity activity, final UpdateCallback callback) {
        if (activity == null) {
            if (callback != null) {
                callback.onNoUpdateRequired("null_activity");
            }
            return;
        }

        activity.runOnUiThread(() -> {
            if (activity.isFinishing() || activity.isDestroyed()) {
                if (callback != null) {
                    callback.onNoUpdateRequired("activity_not_active");
                }
                return;
            }

            if (sIsCheckOrFlowActive) {
                Log.d(TAG, "Update check or flow already active; skipping duplicate request.");
                return;
            }

            sIsCheckOrFlowActive = true;

            try {
                if (sAppUpdateManager == null) {
                    sAppUpdateManager = AppUpdateManagerFactory.create(activity.getApplicationContext());
                }

                sAppUpdateManager.getAppUpdateInfo()
                        .addOnSuccessListener(appUpdateInfo -> handleAppUpdateInfo(activity, appUpdateInfo, callback))
                        .addOnFailureListener(e -> {
                            sIsCheckOrFlowActive = false;
                            String msg = e != null ? e.getMessage() : "unknown_error";
                            Log.w(TAG, "getAppUpdateInfo failed (expected on sideloaded/offline builds): " + msg);
                            if (callback != null) {
                                callback.onNoUpdateRequired("check_failed:" + msg);
                            }
                        });
            } catch (Exception e) {
                sIsCheckOrFlowActive = false;
                Log.e(TAG, "Unexpected error while starting Play In-App Update check.", e);
                if (callback != null) {
                    callback.onNoUpdateRequired("exception:" + e.getMessage());
                }
            }
        });
    }

    private static void handleAppUpdateInfo(
            final Activity activity,
            final AppUpdateInfo appUpdateInfo,
            final UpdateCallback callback
    ) {
        if (activity.isFinishing() || activity.isDestroyed()) {
            sIsCheckOrFlowActive = false;
            return;
        }

        final int availability = appUpdateInfo.updateAvailability();
        final AppUpdateOptions immediateOptions = AppUpdateOptions.defaultOptions(AppUpdateType.IMMEDIATE);

        final boolean shouldResume = availability == UpdateAvailability.DEVELOPER_TRIGGERED_UPDATE_IN_PROGRESS;
        final boolean shouldStart = availability == UpdateAvailability.UPDATE_AVAILABLE
                && appUpdateInfo.isUpdateTypeAllowed(immediateOptions);

        if (!shouldResume && !shouldStart) {
            sIsCheckOrFlowActive = false;
            Log.d(TAG, "No immediate update required. availability=" + availability);
            if (callback != null) {
                callback.onNoUpdateRequired("availability=" + availability);
            }
            return;
        }

        Log.i(TAG, "Starting Google Play Immediate Update flow. availability=" + availability
                + ", availableVersionCode=" + appUpdateInfo.availableVersionCode());

        if (callback != null) {
            callback.onUpdateFlowStarted();
        }

        sAppUpdateManager.startUpdateFlow(appUpdateInfo, activity, immediateOptions)
                .addOnSuccessListener(resultCode -> {
                    sIsCheckOrFlowActive = false;
                    if (resultCode != null && resultCode == Activity.RESULT_OK) {
                        Log.i(TAG, "Immediate update flow accepted (RESULT_OK); Play Store is installing.");
                    } else {
                        int code = resultCode != null ? resultCode : -100;
                        Log.w(TAG, "Immediate update flow cancelled or failed. resultCode=" + code);
                        if (callback != null) {
                            callback.onUpdateCancelledOrFailed(code, "result_code_" + code);
                        }
                    }
                })
                .addOnFailureListener(e -> {
                    sIsCheckOrFlowActive = false;
                    String msg = e != null ? e.getMessage() : "start_update_flow_failed";
                    Log.e(TAG, "startUpdateFlow failed: " + msg, e);
                    if (callback != null) {
                        callback.onUpdateCancelledOrFailed(-99, msg);
                    }
                });
    }
}
