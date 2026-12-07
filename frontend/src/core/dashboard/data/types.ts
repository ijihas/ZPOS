// Shapes of /api/companies/mine and /api/modules (see backend MyCompanyResponse, ModuleResponse).
export type TaxMode = 'None' | 'IndiaGST' | 'GCCVAT'

export type CompanyStatus = 'Active' | 'Suspended'

export type ModuleStatus = 'NotEnabled' | 'Active' | 'Disabled'

export type SubscriptionSummary = {
  planKey: string
  planName: string
  status: 'Trial' | 'Active' | 'PastDue' | 'Cancelled'
  startsAt: string
  endsAt: string | null
  daysLeft: number | null
}

export type Company = {
  id: string
  name: string
  code: string
  industry: string | null
  country: string
  currency: string
  timezone: string
  taxMode: TaxMode
  taxRegistrationNo: string | null
  address: string | null
  status: CompanyStatus
  logoUrl: string | null
  defaultLanguage: string
  role: string
  activeAppCount: number
  activeUserCount: number
  subscription: SubscriptionSummary | null
}

/** An application with its status for the selected company. Name/description come from i18n (apps.<key>). */
export type AppModule = {
  key: string
  requiresKeys: string[]
  isComingSoon: boolean
  /** Inventory & Accounts: on for every company, cannot be disabled. */
  isAlwaysOn: boolean
  includedInPlan: boolean
  status: ModuleStatus
  enabledAt: string | null
}
