package com.farzetkigames.arrowswarm.review;

import android.app.Activity;
import android.util.Log;

import com.google.android.play.core.review.ReviewInfo;
import com.google.android.play.core.review.ReviewManager;
import com.google.android.play.core.review.ReviewManagerFactory;

/**
 * Lightweight bridge for the Google Play In-App Review flow (Play Review 2.0.x).
 * Google decides whether the card is actually shown (quota), so the game never
 * learns the outcome and must not gate anything on it.
 */
public final class PlayReviewBridge {
    private static final String TAG = "ArrowSwarmReview";
    private static boolean sActive;

    private PlayReviewBridge() {
    }

    public static void requestReview(final Activity activity) {
        if (activity == null) {
            return;
        }
        activity.runOnUiThread(() -> {
            if (sActive || activity.isFinishing() || activity.isDestroyed()) {
                return;
            }
            sActive = true;
            try {
                final ReviewManager manager = ReviewManagerFactory.create(activity);
                manager.requestReviewFlow().addOnCompleteListener(request -> {
                    if (!request.isSuccessful()) {
                        sActive = false;
                        Log.w(TAG, "Review flow request failed", request.getException());
                        return;
                    }
                    ReviewInfo info = request.getResult();
                    manager.launchReviewFlow(activity, info).addOnCompleteListener(done -> {
                        sActive = false;
                        Log.d(TAG, "Review flow finished");
                    });
                });
            } catch (Throwable error) {
                sActive = false;
                Log.w(TAG, "Review flow unavailable", error);
            }
        });
    }
}
