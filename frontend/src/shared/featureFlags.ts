// Feature flags compiled into the app. Turn one on only when the backend supports it.
export const featureFlags = {
  /** Email verification at sign-up (spec 4.1): the "Email Verified" badge and locked email field. Off until it exists. */
  emailVerification: false,
} as const
