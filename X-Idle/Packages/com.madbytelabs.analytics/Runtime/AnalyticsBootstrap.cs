using System;
using UnityEngine;

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Firebase;
using Firebase.Crashlytics;
using Firebase.Extensions;
#endif

namespace MadByteLabs.Analytics
{
    public static class AnalyticsBootstrap
    {
        public static void Initialize(string[] currencies, string[] itemTypes)
        {
            var settings = Resources.Load<AnalyticsSettings>("AnalyticsSettings");
            if (settings == null)
                return;

            if (Application.isEditor)
            {
                if (settings.LogEventsInEditor)
                    AnalyticsService.Configure(new DebugAnalyticsProvider());
                return;
            }

            if (Debug.isDebugBuild && !settings.SendDevelopmentBuildEvents)
                return;

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (settings.EnableGameAnalytics)
            {
                try
                {
                    if (GameAnalyticsProvider.Initialize(currencies, itemTypes))
                        AnalyticsService.Configure(new GameAnalyticsProvider());
                    else
                        Debug.LogWarning("GameAnalytics has no keys configured for this platform.");
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"GameAnalytics initialization failed: {exception.GetType().Name}");
                }
            }

            if (settings.EnableCrashlytics)
                InitializeCrashlytics();
#endif
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private static void InitializeCrashlytics()
        {
            try
            {
                FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
                {
                    if (task.IsCanceled || task.IsFaulted || task.Result != DependencyStatus.Available)
                    {
                        Debug.LogWarning("Firebase Crashlytics dependencies are unavailable.");
                        return;
                    }

                    try
                    {
                        _ = FirebaseApp.DefaultInstance;
                        Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                        Crashlytics.IsCrashlyticsCollectionEnabled = true;
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning($"Crashlytics initialization failed: {exception.GetType().Name}");
                    }
                });
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Firebase dependency check failed: {exception.GetType().Name}");
            }
        }
#endif
    }
}
