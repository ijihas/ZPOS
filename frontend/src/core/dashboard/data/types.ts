// Dashboard data shapes used by the launcher; dashboardApi maps the API responses (/api/companies/mine, /api/modules) to them.
export type BusinessType = 'Retail' | 'RetailAndDistribution' | 'Restaurant' | 'Laundry' | 'Gym' | 'Other'

/** The subscription plan key from the server (trial, starter, professional), or "none". */
export type Plan = string

export type CompanyStatus = 'Active' | 'Suspended'

export type ModuleStatus = 'NotEnabled' | 'Active' | 'Disabled'

export type AppTint = 'blue' | 'orange' | 'teal' | 'purple' | 'red' | 'green'

export type AppIcon = 'shopping-cart' | 'utensils' | 'washing-machine' | 'dumbbell' | 'concierge-bell' | 'truck' | 'users'

export type Company = {
  id: string
  name: string
  code: string
  logoUrl?: string
  businessType: BusinessType
  plan: Plan
  status: CompanyStatus
  activeAppCount: number
  activeUserCount: number
  /** ISO 4217, e.g. "AED". */
  currency?: string
}

/** An application from the catalogue with its status for one company. Name/description come from i18n (apps.<key>). */
export type AppModule = {
  key: string
  icon: AppIcon
  tint: AppTint
  requiresKeys: string[]
  status: ModuleStatus
}
