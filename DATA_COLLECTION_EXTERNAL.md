# PanelSDK — Data Collection Disclosure

*Applies to PanelSDK for Android, version 1.0.11. Prepared by Apptopia for partners integrating the SDK.*

> This document is a technical description of the data PanelSDK collects and transmits. It is not a privacy
> policy and does not replace the terms of the partner agreement or any user-facing disclosure the partner is
> required to provide.

## 1. Overview

PanelSDK is a library embedded in a partner's Android app. Its purpose is to measure how the apps on a
participating device are used, for opinion-panel and market-research purposes. It works only when **both** of
the following hold:

1. the user has granted the Android **Usage Access** permission (`PACKAGE_USAGE_STATS`) to the host app, and
2. the user has **consented** through the host app, and collection has not been disabled remotely.

With those in place, the SDK reads the device's app-usage history through Android's public
[`UsageStatsManager`](https://developer.android.com/reference/android/app/usage/UsageStatsManager) API and
transmits it periodically (roughly hourly) over HTTPS. On the first run after consent it also transmits the
usage history already present on the device, up to the preceding 10 days.

A small number of records that describe the SDK itself, not the user's behaviour, are transmitted regardless
of consent; they are marked as such in §2.

## 2. What is transmitted

| Record | Contents | Requires consent |
|---|---|---|
| **Usage events** (§4.1) | Per-app foreground/background transitions and other system usage events, with timestamps | Yes, plus Usage Access |
| **Daily usage statistics** (§4.2) | Per-app time-in-foreground and last-used timestamps, aggregated by Android per day | Yes, plus Usage Access |
| **Install record** (§4.3) | Device make, model, CPU architecture, memory limit, SIM/network country; sent once | Yes |
| **Consent record** (§4.5) | The user's consent decision and when it was made | n/a |
| **Heartbeat** (§4.4) | SDK status flags; no usage data | No |
| **Permission analytics** (§4.6) | Whether Usage Access is granted; no usage data | No |
| **Push notification token** (§4.7) | Only if the host app passes one to the SDK | No |
| **Diagnostic logs** (§4.8) | SDK operational log lines; no usage data | No |
| **Configuration request** | Carries only the install and partner identifiers; no body | n/a |

Every transmission is accompanied by the identifiers in §3. The SDK transmits nothing else.

## 3. Identifiers

| Identifier | What it is |
|---|---|
| **Install ID** (`installId`) | A random UUID generated on the device the first time the SDK runs and stored in the host app's private storage. It is not derived from any hardware or advertising identifier, does not survive app reinstall, and is the only per-device identity used. |
| **Partner ID** (`partnerId`) | Identifies the partner whose app embeds the SDK. |
| **Partner app ID** (`partnerAppId`) | The host app's package name. |
| Host app version | Package name, version name and version code of the host app. |
| SDK version | The PanelSDK version string. |

The SDK does **not** read or transmit the Google Advertising ID, Android ID, IMEI, serial number, MAC address,
phone number, or any account identifier.

## 4. Schemas

Types: `String`, `Long` (64-bit integer; all timestamps are milliseconds since the Unix epoch), `Int`, `Boolean`.
All bodies are JSON.

### 4.1 Usage events

Usage events are transmitted in batches. A batch has the following shape:

```json
{
  "partnerId": "…",
  "installId": "…",
  "partnerAppId": "com.partner.app",
  "collectedAt": 1726300000000,
  "additionalInfo": { … Device context, §4.9 … },
  "metadata":       { … Batch metadata, §4.10 … },
  "data": [
    {
      "appId": "com.example.game",
      "versionName": "4.2.1",
      "versionCode": 4210,
      "events": [
        { "eventType": 1, "eventSource": "com.example.game.MainActivity", "timestamp": 1726299871234 }
      ]
    }
  ]
}
```

| Field | Type | Description |
|---|---|---|
| partnerId, installId, partnerAppId | String | Identifiers, §3 |
| collectedAt | Long | When the SDK read this data from the device |
| additionalInfo | object | Device context at collection time, §4.9 |
| metadata | object | Batch metadata, §4.10 |
| data | array | One entry per app that had events in the period; may be empty |

**Per-app entry**

| Field | Type | Description |
|---|---|---|
| appId | String | Package name of the app the events belong to. `"android"` for system-level events such as screen on/off. |
| versionName | String | Installed version name of that app; `"n/a"` if not available |
| versionCode | Long | Installed version code of that app; `0` if not available |
| events | array | The events, see below |

**Event**

| Field | Type | Description |
|---|---|---|
| eventType | Int | Android `UsageEvents.Event` type code as defined by Google, §5 |
| eventSource | String | The value Android reports alongside the event, typically the component class name, §5 |
| timestamp | Long | When Android recorded the event |

### 4.2 Daily usage statistics

Android maintains per-app usage aggregates in daily buckets. The SDK transmits the buckets that overlap the
collection period.

```json
{
  "partnerId": "…", "installId": "…", "partnerAppId": "com.partner.app",
  "collectedAt": 1726300000000,
  "additionalInfo": { … },
  "metadata": { … },
  "data": [
    {
      "windowStartTime": 1726185600000,
      "windowEndTime": 1726272000000,
      "packageStats": [ { … per-app statistics … } ]
    }
  ]
}
```

Top-level fields are as in §4.1. Each entry in `data` is one daily bucket:

| Field | Type | Description |
|---|---|---|
| windowStartTime | Long | Start of the bucket |
| windowEndTime | Long | End of the bucket |
| packageStats | array | One entry per app with activity in the bucket |

**Per-app statistics** (values come directly from Android's `UsageStats`; fields marked † are `0` on Android 9 and below)

| Field | Type | Description |
|---|---|---|
| appId | String | Package name |
| versionName | String | Installed version name; `"n/a"` if not available |
| versionCode | Long | Installed version code; `0` if not available |
| lastTimeUsed | Long | Last time the app was in the foreground |
| lastTimeVisible † | Long | Last time the app was visible on screen |
| lastTimeForegroundServiceUsed † | Long | Last time a foreground service of the app ran |
| totalTimeInForeground | Long | Milliseconds the app was in the foreground within the bucket |
| totalTimeVisible † | Long | Milliseconds the app was visible within the bucket |
| totalTimeForegroundServiceUsed † | Long | Milliseconds a foreground service of the app ran within the bucket |

### 4.3 Install record

Sent once per install ID.

| Field | Type | Description |
|---|---|---|
| partnerId, partnerAppId, installId | String | Identifiers, §3 |
| otherData | Map<String,String> | Device description, keys below |

| Key | Contents | Example |
|---|---|---|
| vendor | Device manufacturer | `samsung` |
| model | Device model | `SM-S911B` |
| cpu | Supported CPU architectures | `arm64-v8a, armeabi-v7a, armeabi` |
| ram | Memory limit of the host app's runtime, in MB. This is **not** the device's physical RAM. | `512` |
| network_country | ISO country code of the current mobile network; empty if unavailable | `us` |
| sim_country | ISO country code of the SIM provider; empty if unavailable | `us` |

### 4.4 Heartbeat

Sent periodically while the SDK is active. Contains no usage data.

| Field | Type | Description |
|---|---|---|
| installId, partnerId, partnerAppId | String | Identifiers, §3 |
| timestamp | Long | When the heartbeat was created |
| state.initCompleted | Boolean | The SDK has been initialised in the current app process |
| state.jobScheduled | Boolean | Periodic collection is scheduled |
| state.consent | Boolean | The consent value currently stored on the device |
| state.permissionAcquired | Boolean | Usage Access is granted |
| state.version | String | SDK version |

### 4.5 Consent record

Sent when the user's consent decision changes.

| Field | Type | Description |
|---|---|---|
| installId, partnerId | String | Identifiers, §3 |
| consent | Boolean | The user's decision |
| timestamp | Long | When the user made the decision |

### 4.6 Permission analytics

Sent when the host app reports a change in the Usage Access permission. Contains no usage data.

| Field | Type | Description |
|---|---|---|
| timestamp | Long | When the change was reported |
| partnerId, installId, partnerAppId | String | Identifiers, §3 |
| attributeName | String | `"PACKAGE_USAGE_STATS"` |
| attributeValue | String | `"true"` if granted, `"false"` if not |

### 4.7 Push notification token

Sent only if the host app passes a push token to the SDK, and only when the value changes.

```json
{ "token": "<push token exactly as supplied by the host app>" }
```

### 4.8 Diagnostic logs

The SDK keeps a small operational log on the device and uploads it periodically. Lines contain a timestamp,
a severity level, a component tag and a message such as "collection finished", record counts, timing
information and HTTP status codes of the SDK's own requests. The logs do not contain usage events, usage
statistics, or responses received from the server.

### 4.9 Device context (`additionalInfo`)

Attached to every usage-events and daily-statistics batch. All values are strings.

| Key | Values | Notes |
|---|---|---|
| battery_percentage | e.g. `"89.5"`; `"-1"` if unavailable | |
| is_charging | `"true"`, `"false"`, `"unknown"` | |
| networkType | `"WIFI"`, `"ETHERNET"`, `"2G"`, `"3G"`, `"4G"`, `"5G"`, `"?"`, `"-"`, `"unknown"` | `"unknown"` unless the host app holds `READ_PHONE_STATE`; `"-"` when there is no active network |
| locale | ISO country code of the device's default locale, e.g. `"US"`; `"-"` if none | A settings value, not a location |
| version | SDK version | |

### 4.10 Batch metadata (`metadata`)

Bookkeeping that lets the receiving side reassemble and validate batches. Contains no usage data.

| Field | Type | Description |
|---|---|---|
| requestSeq | Long | Sequence number of the collection run this batch belongs to |
| startTimestamp | Long | Start of the period the batch covers |
| stopTimestamp | Long | End of the period the batch covers |
| totalRecords | Int | Total records in the collection run, across all its batches |
| parcelSeq | Int | Position of this batch within the run, starting at 1 |
| parcelRecords | Int | Records in this batch |
| parcelType | String | `"events"` or `"metrics"` |

## 5. Usage event types

All usage data is obtained through Android's public, documented **`UsageStatsManager`** API, which the platform
makes available to any app the user has granted Usage Access. The SDK adds no instrumentation of its own and
does not observe other apps directly; it reads what Android has already recorded.

- `eventType` is the integer code Android assigns in
  [`android.app.usage.UsageEvents.Event`](https://developer.android.com/reference/android/app/usage/UsageEvents.Event).
  The meaning of each code, and which codes the platform exposes to third-party apps on a given Android version,
  are defined by Google in that reference.
- `eventSource` is the value Android reports alongside the event: the component class name
  ([`getClassName()`](https://developer.android.com/reference/android/app/usage/UsageEvents.Event#getClassName())),
  or, where the event type carries one, the public accessor value instead — the new
  [`Configuration`](https://developer.android.com/reference/android/app/usage/UsageEvents.Event#getConfiguration())
  values for configuration changes, the new
  [standby bucket](https://developer.android.com/reference/android/app/usage/UsageEvents.Event#getAppStandbyBucket())
  for bucket changes, the interaction category/action
  [extras](https://developer.android.com/reference/android/app/usage/UsageEvents.Event#getExtras()) on
  Android 15+, and the notification **channel identifier** (never title, text or sender) for interruptive
  notifications. `"main"` is used when Android reports no value.
- The per-app statistics in §4.2 are the public fields of
  [`android.app.usage.UsageStats`](https://developer.android.com/reference/android/app/usage/UsageStats),
  transmitted unchanged.

## 6. What is not collected

The SDK has no access to, and never transmits:

- Advertising ID, Android ID, IMEI, serial number, MAC address or any other hardware identifier
- Location or GPS data (country fields are the SIM/network ISO country and the OS locale setting)
- Notification titles, text, images or senders
- Contacts, accounts, phone numbers, call or SMS history, messages, photos or files
- Screen contents, keystrokes, browsing history, or anything the user does inside other apps beyond the
  usage events Android itself records and exposes through `UsageStatsManager` (§5)
- Physical RAM size

## 7. Transport and security

All data is transmitted over HTTPS to Apptopia-operated infrastructure. Bodies are compressed in transit. Data
awaiting transmission is held in the host app's private storage, which other apps on the device cannot read.
Once the user withdraws consent through the host app, collection and transmission of usage data stop
immediately on the device, and the consent record (§4.5) is transmitted so the change is reflected server-side.

---

*© Apptopia. This document describes SDK behaviour as of the version stated above and may be updated with
subsequent releases. Questions about this document should be directed to your Apptopia partner contact.*
