// Shapes of /api/companies/mine and /api/modules (see backend MyCompanyResponse, ModuleResponse).
export type BusinessType = 'Laundry' | 'Supermarket' | 'Restaurant' | 'Gym' | 'VanSales'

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
  businessType: BusinessType
  country: string
  currency: string
  timezone: string
  taxMode: TaxMode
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
  includedInPlan: boolean
  status: ModuleStatus
  enabledAt: string | null
}
