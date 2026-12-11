export type NavigationScreen = {
  key: string
  name: string
  module: string
  category: 'Screens & Forms' | 'Masters' | 'Transactions' | 'Reports' | 'Settings'
  route: string
  icon: string
  keywords: string[]
  requiredPermission: string | null
}

export type SearchRecord = {
  id: string
  name: string
  description: string
  module: string
  breadcrumb: string
  route: string
  icon: string
}

export type SearchPage<T> = {
  items: T[]
  page: number
  pageSize: number
  hasMore: boolean
}
