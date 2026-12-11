// Dashboard data access: use live company endpoints when a bearer token exists; preserve the unauthenticated preview fixture.
import { mockCatalogue, mockCompanies, mockCompanyModules } from './mockData'
import type { AppModule, BusinessType, Company } from './types'
import { api, getAuthToken } from '@/shared/api/client'

const MOCK_DELAY_MS = 400

const delay = <T,>(value: T): Promise<T> => new Promise((resolve) => setTimeout(() => resolve(value), MOCK_DELAY_MS))

/** Dev aid: open the page with ?mock=empty to see the "no companies" state. */
const simulateNoCompanies = () => new URLSearchParams(window.location.search).get('mock') === 'empty'

const statusesFor = (companyId: string) => (mockCompanyModules[companyId] ??= {})

function countActive(companyId: string): number {
  return Object.values(statusesFor(companyId)).filter((s) => s === 'Active').length
}

export async function getMyCompanies(): Promise<Company[]> {
  if (getAuthToken()) {
    const companies = await api.get<Company[]>('/companies/mine')
    return companies.map(company => ({
      ...company,
      activeAppCount: company.activeAppCount ?? 0,
      activeUserCount: company.activeUserCount ?? 0,
    }))
  }
  if (simulateNoCompanies()) return delay([])
  return delay(mockCompanies.map((c) => ({ ...c, activeAppCount: countActive(c.id) })))
}

/** Later: api.get<AppModule[]>('/modules') with the company token for companyId. */
export function getCompanyModules(companyId: string): Promise<AppModule[]> {
  const statuses = statusesFor(companyId)
  return delay(mockCatalogue.map((m) => ({ ...m, status: statuses[m.key] ?? 'NotEnabled' })))
}

/** The applications a new company can be created with (no company needed). Later: api.get('/modules/catalogue'). */
export function getAppCatalogue(): Promise<Omit<AppModule, 'status'>[]> {
  return delay(mockCatalogue)
}

export type NewCompany = { name: string; appKeys: string[] }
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

export class CreateCompanyError extends Error {
  readonly code: 'company.name_required' | 'company.apps_required' | 'module.requires'

  constructor(code: CreateCompanyError['code'], message: string) {
    super(message)
    this.code = code
  }
}

/** The business type shown on the company card follows the first chosen app (catalogue order). */
const businessTypeByApp: Record<string, BusinessType> = {
  supermarket: 'Retail',
  restaurant: 'Restaurant',
  waiter: 'Restaurant',
  laundry: 'Laundry',
  gym: 'Gym',
  'van-sales': 'RetailAndDistribution',
  crm: 'Other',
}

/**
 * Creates a company connected to the chosen applications.
 * Later: api.post('/companies') → api.post('/auth/select-company') → api.post(`/modules/${key}/enable`) per app.
 */
export async function createCompany({ name, appKeys }: NewCompany): Promise<Company> {
  const trimmed = name.trim()
  if (!trimmed) throw new CreateCompanyError('company.name_required', 'Company name is required')
  const keys = mockCatalogue.map((m) => m.key).filter((k) => appKeys.includes(k))
  if (keys.length === 0) throw new CreateCompanyError('company.apps_required', 'Choose at least one application')
  const missing = mockCatalogue.filter((m) => keys.includes(m.key)).flatMap((m) => m.requiresKeys).filter((k) => !keys.includes(k))
  if (missing.length > 0) throw new CreateCompanyError('module.requires', `Requires ${missing.join(', ')}`)

  await delay(undefined)
  const initials = trimmed.split(/\s+/).slice(0, 3).map((w) => w[0]).join('').toUpperCase()
  const number = String(mockCompanies.length + 1).padStart(3, '0')
  const id = `c-${crypto.randomUUID()}`
  const company = {
    id,
    name: trimmed,
    code: `${initials || 'CO'}-${number}`,
    businessType: businessTypeByApp[keys[0]] ?? 'Other',
    plan: 'Free' as const,
    status: 'Active' as const,
    activeUserCount: 1,
  }

  mockCompanies.push(company)
  mockCompanyModules[id] = Object.fromEntries(keys.map((k) => [k, 'Active' as const]))
  return { ...company, activeAppCount: keys.length }
}

export function createCompanyProfile(company: CompanySetup): Promise<Company> {
  return api.post<Company>('/companies', {
    ...company,
    financialYearStartDate: company.financialYearStartDate || null,
    financialYearEndDate: company.financialYearEndDate || null,
    defaultTaxRate: company.defaultTaxRate,
  })
}
