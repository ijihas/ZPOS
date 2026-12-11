// Launcher data access over the API: the user's companies (/companies/mine), the selected company's applications
// (/modules, with that company's token) and company creation. Server shapes are mapped to the launcher's types here.
import { api } from '@/shared/api/client'
import type { Session } from '@/shared/api/session'
import { appCatalogue, appKeyFor, serverKeyFor } from './appCatalogue'
import type { AppModule, BusinessType, Company, ModuleStatus } from './types'

/** GET /api/companies/mine (MyCompanyResponse). */
type ServerCompany = {
  id: string
  name: string
  code: string
  industry: string | null
  currency: string
  status: Company['status']
  logoUrl: string | null
  activeAppCount: number
  activeUserCount: number
  subscription: { planKey: string; planName: string; status: string } | null
}

/** GET /api/modules (ModuleResponse). */
type ServerModule = { key: string; requiresKeys: string[]; isComingSoon: boolean; status: ModuleStatus }

const businessTypeByIndustry: Record<string, BusinessType> = {
  supermarket: 'Retail', grocery: 'Retail', retail: 'Retail', fashion: 'Retail', electronics: 'Retail', pharmacy: 'Retail', hardware: 'Retail',
  distribution: 'RetailAndDistribution',
  restaurant: 'Restaurant', cafe: 'Restaurant',
  laundry: 'Laundry',
  gym: 'Gym',
}

const toCompany = (c: ServerCompany): Company => ({
  id: c.id,
  name: c.name,
  code: c.code,
  logoUrl: c.logoUrl ?? undefined,
  businessType: (c.industry && businessTypeByIndustry[c.industry]) || 'Other',
  plan: c.subscription?.planKey ?? 'none',
  status: c.status,
  activeAppCount: c.activeAppCount,
  activeUserCount: c.activeUserCount,
  currency: c.currency,
})

export async function getMyCompanies(): Promise<Company[]> {
  return (await api.get<ServerCompany[]>('/companies/mine')).map(toCompany)
}

/** The applications of the company in the current (company) token, in the launcher's order; unknown keys are skipped. */
export async function getCompanyModules(): Promise<AppModule[]> {
  const server = await api.get<ServerModule[]>('/modules')
  return appCatalogue.flatMap((app) => {
    const m = server.find((s) => s.key === serverKeyFor(app.key))
    return m ? [{ ...app, requiresKeys: m.requiresKeys.map(appKeyFor), status: m.status }] : []
  })
}

export const enableModule = (appKey: string) => api.post<void>(`/modules/${serverKeyFor(appKey)}/enable`)

export type CompanySetup = {
  name: string
  businessType: BusinessType
  contactPerson: string
  mobileNumber: string
  whatsappNumber: string
  emailAddress: string
  website: string
  logoUrl: string
  countryCode: string
  stateRegion: string
  city: string
  addressLine1: string
  addressLine2: string
  postalCode: string
  baseCurrency: string
  financialYearStartDate: string
  financialYearEndDate: string
  branchName: string
  branchCode: string
  taxType: 'VAT' | 'GST' | 'SalesTax' | 'NoTax'
  taxRegistrationNumber: string
  defaultTaxRate: number | null
  taxInclusivePricing: boolean
  taxExclusivePricing: boolean
}

/** POST /api/companies: the new company and a session already switched to it (head office). */
export async function createCompanyProfile(company: CompanySetup): Promise<{ company: Company; session: Session }> {
  const created = await api.post<{ company: ServerCompany; session: Session }>('/companies', {
    ...company,
    financialYearStartDate: company.financialYearStartDate || null,
    financialYearEndDate: company.financialYearEndDate || null,
    defaultTaxRate: company.defaultTaxRate,
  })
  return { company: toCompany(created.company), session: created.session }
}
