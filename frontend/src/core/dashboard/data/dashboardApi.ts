// Launcher data access over the API.
import { api } from '@/shared/api/client'
import type { AppModule, Company } from './types'

export const getMyCompanies = () => api.get<Company[]>('/companies/mine')

/** Modules of the company in the current (company) token. */
export const getCompanyModules = () => api.get<AppModule[]>('/modules')

export const enableModule = (key: string) => api.post<void>(`/modules/${key}/enable`)

export const disableModule = (key: string) => api.post<void>(`/modules/${key}/disable`)
