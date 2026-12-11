import { useEffect, useMemo, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { strToU8, unzipSync, zipSync } from 'fflate'
import { ArrowDownToLine, ArrowUpFromLine, ChevronDown, ChevronRight, CircleAlert, FileText, FolderClosed, Landmark, Plus, RotateCcw, Save, Search, ShieldCheck, X } from 'lucide-react'
import { ApiError, api } from '@/shared/api/client'
import { Button } from '@/shared/ui'

type Classification = 'Asset' | 'Liability' | 'Equity' | 'Income' | 'Expense'
type AccountGroup = {
  id: string
  code: string
  name: string
  parentGroupId: string | null
  parentGroupName: string | null
  classification: Classification
  allowsPosting: boolean
  isActive: boolean
  isSystemRequired: boolean
  children: AccountGroup[]
  hasChildren?: boolean
  normalBalance?: 'Debit' | 'Credit'
  codePrefix?: string
  ledgerNumberWidth?: number
  ledgerNumberStep?: number
}
type AccountGroupPage = { items: AccountGroup[]; page: number; pageSize: number; totalCount: number; totalPages: number }
type Account = {
  id: string
  code: string
  name: string
  accountGroupId: string
  accountGroupCode: string
  accountGroupName: string
  type: Classification
  isActive: boolean
  isSystemRequired: boolean
  description: string | null
}
type AccountPage = { items: Account[]; page: number; pageSize: number; totalCount: number; totalPages: number }
type AccountForm = { id?: string; code: string; name: string; accountGroupId: string; isActive: boolean; description: string }
type GroupForm = { id?: string; code: string; name: string; parentGroupId: string; isActive: boolean }
type ImportRow = { rowNumber: number; code: string | null; name: string; parentGroup: string; ledgerType: string; activeStatus: string }
type ImportResultRow = { rowNumber: number; code: string | null; name: string; parentGroup: string; type: Classification | null; isActive: boolean | null; errors: string[] }
type ImportPreview = { totalRows: number; validRows: number; invalidRows: number; rows: ImportResultRow[] }
type AuditEntry = { id: string; action: string; changedByUserId: string | null; createdAt: string; beforeJson: string | null; afterJson: string | null }
type ImportMapping = { code: string; name: string; parentGroup: string; ledgerType: string; activeStatus: string }

const pageSizes = [10, 25, 50, 100]
const classifications: Classification[] = ['Asset', 'Liability', 'Equity', 'Income', 'Expense']
const inputClass = 'mt-1 h-10 w-full rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100'
const labelClass = 'block text-xs font-medium text-slate-700'
const emptyForm = (accountGroupId = ''): AccountForm => ({
  code: '',
  name: '',
  accountGroupId,
  isActive: true,
  description: '',
})
const emptyGroupForm = (): GroupForm => ({ code: '', name: '', parentGroupId: '', isActive: true })
const errorMessage = (error: unknown) => {
  if (error instanceof ApiError) {
    if (error.body && typeof error.body === 'object') {
      const body = error.body as { detail?: unknown; title?: unknown; errors?: Record<string, string[]> }
      if (typeof body.detail === 'string') return body.detail
      if (typeof body.title === 'string') return body.title
      if (body.errors) return Object.values(body.errors).flat().join(' ')
    }
    return `The request failed (${error.status}).`
  }
  return error instanceof Error ? error.message : 'An unexpected error occurred.'
}
const apiFieldErrors = (error: unknown) => {
  if (!(error instanceof ApiError) || !error.body || typeof error.body !== 'object') return {}
  const body = error.body as { errors?: Record<string, string[]> }
  return Object.fromEntries(Object.entries(body.errors ?? {}).map(([field, messages]) => [field, messages.join(' ')]))
}

function flattenGroups(groups: AccountGroup[]): AccountGroup[] {
  return groups.flatMap(group => [group, ...flattenGroups(group.children)])
}

function flattenGroupOptions(groups: AccountGroup[], depth = 0): Array<{ group: AccountGroup; label: string }> {
  return groups.flatMap(group => [
    { group, label: `${'— '.repeat(depth)}${groupLabel(group)}` },
    ...flattenGroupOptions(group.children, depth + 1),
  ])
}

function flattenVisibleGroups(groups: AccountGroup[], collapsedIds: Set<string>, forceExpanded: boolean, depth = 0): Array<{ group: AccountGroup; depth: number }> {
  return groups.flatMap(group => [
    { group, depth },
    ...((forceExpanded || !collapsedIds.has(group.id)) ? flattenVisibleGroups(group.children, collapsedIds, forceExpanded, depth + 1) : []),
  ])
}

function descendantsOf(group: AccountGroup): string[] {
  return group.children.flatMap(child => [child.id, ...descendantsOf(child)])
}

function groupLabel(group: AccountGroup): string {
  return `${group.code} · ${group.name}`
}

function parseCsv(text: string): string[][] {
  const rows: string[][] = []
  let row: string[] = []
  let value = ''
  let quoted = false
  for (let index = 0; index < text.length; index += 1) {
    const character = text[index]
    if (quoted) {
      if (character === '"' && text[index + 1] === '"') {
        value += '"'
        index += 1
      } else if (character === '"') quoted = false
      else value += character
    } else if (character === '"') quoted = true
    else if (character === ',') {
      row.push(value)
      value = ''
    } else if (character === '\n' || character === '\r') {
      if (character === '\r' && text[index + 1] === '\n') index += 1
      row.push(value)
      if (row.some(cell => cell.trim())) rows.push(row)
      row = []
      value = ''
    } else value += character
  }
  row.push(value)
  if (row.some(cell => cell.trim())) rows.push(row)
  return rows
}

function normalizeHeader(value: string) {
  return value.trim().toLowerCase().replace(/[^a-z]/g, '')
}

function guessColumn(headers: string[], aliases: string[]) {
  return headers.find(header => aliases.includes(normalizeHeader(header))) ?? ''
}

function classificationStyle(type: Classification) {
  switch (type) {
    case 'Asset': return 'bg-sky-50 text-sky-700'
    case 'Liability': return 'bg-rose-50 text-rose-700'
    case 'Equity': return 'bg-violet-50 text-violet-700'
    case 'Income': return 'bg-emerald-50 text-emerald-700'
    case 'Expense': return 'bg-amber-50 text-amber-700'
  }
}

export default function AccountsPage() {
  const [activeTab, setActiveTab] = useState<'groups' | 'ledgers'>('groups')
  const [groups, setGroups] = useState<AccountGroup[]>([])
  const [groupPageData, setGroupPageData] = useState<AccountGroupPage>({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 })
  const [groupLoadedRequestKey, setGroupLoadedRequestKey] = useState('')
  const [groupQuery, setGroupQuery] = useState('')
  const [appliedGroupSearch, setAppliedGroupSearch] = useState('')
  const [groupPage, setGroupPage] = useState(1)
  const [groupPageSize, setGroupPageSize] = useState(10)
  const [groupRefresh, setGroupRefresh] = useState(0)
  const [groupForm, setGroupForm] = useState<GroupForm>(() => emptyGroupForm())
  const [groupParentSearch, setGroupParentSearch] = useState('')
  const [groupCodeEdited, setGroupCodeEdited] = useState(false)
  const [groupFieldErrors, setGroupFieldErrors] = useState<Record<string, string>>({})
  const [groupSaving, setGroupSaving] = useState(false)
  const [collapsedGroupIds, setCollapsedGroupIds] = useState<Set<string>>(() => new Set())
  const [accounts, setAccounts] = useState<AccountPage>({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 })
  const [loadedRequestKey, setLoadedRequestKey] = useState('')
  const [groupsLoading, setGroupsLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [query, setQuery] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')
  const [groupFilter, setGroupFilter] = useState('')
  const [typeFilter, setTypeFilter] = useState('')
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [refresh, setRefresh] = useState(0)
  const [form, setForm] = useState<AccountForm>(() => emptyForm())
  const [codeEdited, setCodeEdited] = useState(false)
  const [audit, setAudit] = useState<{ account: Account; entries: AuditEntry[] } | null>(null)
  const [importOpen, setImportOpen] = useState(false)
  const [fileName, setFileName] = useState('')
  const [headers, setHeaders] = useState<string[]>([])
  const [rawRows, setRawRows] = useState<string[][]>([])
  const [mapping, setMapping] = useState<ImportMapping>({ code: '', name: '', parentGroup: '', ledgerType: '', activeStatus: '' })
  const [preview, setPreview] = useState<ImportPreview | null>(null)
  const [importBusy, setImportBusy] = useState(false)
  const importInput = useRef<HTMLInputElement>(null)

  const flatGroups = useMemo(() => flattenGroups(groups), [groups])
  const postingGroups = useMemo(() => flatGroups.filter(group => group.isActive && group.allowsPosting), [flatGroups])
  const postingGroupIds = useMemo(() => new Set(postingGroups.map(group => group.id)), [postingGroups])
  const groupOptions = useMemo(() => flattenGroupOptions(groups), [groups])
  const groupRequestKey = useMemo(() => {
    const params = new URLSearchParams({ page: String(groupPage), pageSize: String(groupPageSize) })
    if (appliedGroupSearch) params.set('search', appliedGroupSearch)
    return params.toString()
  }, [appliedGroupSearch, groupPage, groupPageSize])
  const groupLoadKey = `${groupRequestKey}:${groupRefresh}`
  const groupLoading = groupLoadedRequestKey !== groupLoadKey
  const visibleGroupRows = useMemo(
    () => flattenVisibleGroups(groupPageData.items, collapsedGroupIds, Boolean(appliedGroupSearch)),
    [groupPageData.items, collapsedGroupIds, appliedGroupSearch],
  )
  const groupParentOptions = useMemo(() => {
    const editingGroup = flatGroups.find(item => item.id === groupForm.id)
    const excluded = new Set(editingGroup ? [editingGroup.id, ...descendantsOf(editingGroup)] : [])
    return flatGroups.filter(group => group.isActive && !excluded.has(group.id))
  }, [flatGroups, groupForm.id])
  const requestKey = useMemo(() => {
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
    if (appliedSearch) params.set('search', appliedSearch)
    if (groupFilter) params.set('accountGroupId', groupFilter)
    if (typeFilter) params.set('type', typeFilter)
    if (statusFilter !== 'all') params.set('isActive', String(statusFilter === 'active'))
    return params.toString()
  }, [appliedSearch, groupFilter, typeFilter, statusFilter, page, pageSize])
  const loading = loadedRequestKey !== requestKey
  const editingSystemAccount = !!form.id && accounts.items.find(item => item.id === form.id)?.isSystemRequired === true
  const editingSystemGroup = !!groupForm.id && flatGroups.find(item => item.id === groupForm.id)?.isSystemRequired === true

  useEffect(() => {
    let active = true
    api.get<AccountGroup[]>('/account-groups')
      .then(items => {
        if (!active) return
        const all = flattenGroups(items)
        setGroups(items)
        setForm(current => current.accountGroupId || !all.length
          ? current
          : { ...current, accountGroupId: all.find(group => group.allowsPosting && group.isActive)?.id ?? '' })
        setError('')
      })
      .catch(reason => { if (active) setError(errorMessage(reason)) })
      .finally(() => { if (active) setGroupsLoading(false) })
    return () => { active = false }
  }, [groupRefresh])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setAppliedGroupSearch(groupQuery.trim())
      setGroupPage(1)
    }, 300)
    return () => window.clearTimeout(timer)
  }, [groupQuery])

  useEffect(() => {
    if (activeTab !== 'groups') return
    let active = true
    api.get<AccountGroupPage>(`/account-groups/page?${groupRequestKey}`)
      .then(result => { if (active) { setGroupPageData(result); setError('') } })
      .catch(reason => { if (active) setError(errorMessage(reason)) })
      .finally(() => { if (active) setGroupLoadedRequestKey(groupLoadKey) })
    return () => { active = false }
  }, [activeTab, groupRequestKey, groupLoadKey])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setAppliedSearch(query.trim())
      setPage(1)
    }, 300)
    return () => window.clearTimeout(timer)
  }, [query])

  useEffect(() => {
    if (activeTab !== 'ledgers') return
    let active = true
    api.get<AccountPage>(`/accounts?${requestKey}`)
      .then(result => { if (active) { setAccounts(result); setError('') } })
      .catch(reason => { if (active) setError(errorMessage(reason)) })
      .finally(() => { if (active) setLoadedRequestKey(requestKey) })
    return () => { active = false }
  }, [activeTab, requestKey, refresh])

  useEffect(() => {
      if (activeTab !== 'groups' || groupForm.id || groupCodeEdited
        || !groupForm.parentGroupId || !groupForm.name.trim()) return
      let active = true
      const timer = window.setTimeout(() => {
        const params = new URLSearchParams({
          parentGroupId: groupForm.parentGroupId,
          name: groupForm.name.trim(),
        })
        api.get<{ code: string }>(`/account-groups/next-code?${params}`)
          .then(result => { if (active) setGroupForm(current => ({ ...current, code: result.code })) })
          .catch(reason => { if (active) setError(errorMessage(reason)) })
      }, 250)
      return () => { active = false; window.clearTimeout(timer) }
  }, [activeTab, groupForm.id, groupForm.name, groupForm.parentGroupId, groupCodeEdited])

  useEffect(() => {
    if (!form.accountGroupId || form.id || codeEdited) return
    let active = true
    api.get<{ code: string }>(`/accounts/next-code?accountGroupId=${encodeURIComponent(form.accountGroupId)}`)
      .then(result => { if (active) setForm(current => ({ ...current, code: result.code })) })
      .catch(reason => { if (active) setError(errorMessage(reason)) })
    return () => { active = false }
  }, [form.accountGroupId, form.id, codeEdited])

  const updateForm = (update: Partial<AccountForm>) => setForm(current => ({ ...current, ...update }))
  const clearForm = () => {
    setForm(emptyForm(postingGroups[0]?.id ?? ''))
    setCodeEdited(false)
    setError('')
    setNotice('')
  }
  const editAccount = (account: Account) => {
    setForm({
      id: account.id,
      code: account.code,
      name: account.name,
      accountGroupId: account.accountGroupId,
      isActive: account.isActive,
      description: account.description ?? '',
    })
    setCodeEdited(true)
    setError('')
    setNotice('')
  }

  const clearGroupForm = () => {
    setGroupForm(emptyGroupForm())
    setGroupParentSearch('')
    setGroupCodeEdited(false)
    setGroupFieldErrors({})
    setError('')
    setNotice('')
  }

  const editGroup = (group: AccountGroup) => {
    setGroupForm({
      id: group.id,
      code: group.code,
      name: group.name,
      parentGroupId: group.parentGroupId ?? '',
      isActive: group.isActive,
    })
    const parent = flatGroups.find(item => item.id === group.parentGroupId)
    setGroupParentSearch(parent ? groupLabel(parent) : '')
    setGroupCodeEdited(true)
    setGroupFieldErrors({})
    setError('')
    setNotice('')
  }

  const updateGroupForm = (update: Partial<GroupForm>) => {
    setGroupForm(current => ({ ...current, ...update }))
    setGroupFieldErrors(current => {
      const next = { ...current }
      Object.keys(update).forEach(field => delete next[field])
      return next
    })
  }

  const submitGroup = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (groupSaving) return
    const currentGroup = flatGroups.find(item => item.id === groupForm.id)
    const parent = flatGroups.find(item => item.id === groupForm.parentGroupId)
    if (!groupForm.id && !parent) {
      setGroupFieldErrors({ parentGroupId: 'Select an active parent group.' })
      return
    }
    if (!groupForm.id && !groupForm.code.trim()) {
      setGroupFieldErrors({ code: 'Enter a group code or wait for the suggested code.' })
      return
    }
    setGroupSaving(true)
    setError('')
    setNotice('')
    setGroupFieldErrors({})
    const payload = {
      code: groupCodeEdited ? groupForm.code.trim() : '',
      name: groupForm.name.trim(),
      parentGroupId: groupForm.parentGroupId || null,
      classification: parent?.classification ?? currentGroup?.classification ?? 'Asset',
      allowsPosting: currentGroup?.allowsPosting ?? true,
      isActive: groupForm.isActive,
      codePrefix: currentGroup?.codePrefix ?? '',
      ledgerNumberWidth: currentGroup?.ledgerNumberWidth ?? 2,
      ledgerNumberStep: currentGroup?.ledgerNumberStep ?? 1,
    }
    try {
      if (groupForm.id) await api.put(`/account-groups/${encodeURIComponent(groupForm.id)}`, payload)
      else await api.post('/account-groups', payload)
      setNotice(`Account group ${groupForm.id ? 'updated' : 'created'} successfully.`)
      setGroupForm(emptyGroupForm())
      setGroupParentSearch('')
      setGroupCodeEdited(false)
      setGroupPage(1)
      setGroupRefresh(value => value + 1)
    } catch (reason) {
      setGroupFieldErrors(apiFieldErrors(reason))
      setError(errorMessage(reason))
    } finally {
      setGroupSaving(false)
    }
  }

  const deactivateGroup = async (group: AccountGroup) => {
    if (!window.confirm(`Deactivate ${group.code} — ${group.name}?`)) return
    setError('')
    setNotice('')
    try {
      await api.post(`/account-groups/${encodeURIComponent(group.id)}/deactivate`)
      setNotice(`${group.name} was deactivated.`)
      if (groupForm.id === group.id) clearGroupForm()
      setGroupRefresh(value => value + 1)
    } catch (reason) {
      setError(errorMessage(reason))
    }
  }

  const submitAccount = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (saving) return
    setSaving(true)
    setError('')
    setNotice('')
    const payload = {
      code: form.code.trim(),
      name: form.name.trim(),
      accountGroupId: form.accountGroupId,
      isActive: form.isActive,
      description: form.description.trim() || null,
    }
    try {
      if (form.id) await api.put(`/accounts/${encodeURIComponent(form.id)}`, payload)
      else await api.post('/accounts', payload)
      setNotice(`Ledger account ${form.id ? 'updated' : 'created'} successfully.`)
      clearForm()
      setRefresh(value => value + 1)
    } catch (reason) {
      setError(errorMessage(reason))
    } finally {
      setSaving(false)
    }
  }

  const deactivate = async (account: Account) => {
    if (!window.confirm(`Deactivate ${account.code} — ${account.name}? It will remain in the audit history.`)) return
    setError('')
    setNotice('')
    try {
      await api.post(`/accounts/${encodeURIComponent(account.id)}/deactivate`)
      setNotice(`${account.name} was deactivated.`)
      setRefresh(value => value + 1)
    } catch (reason) { setError(errorMessage(reason)) }
  }

  const showAudit = async (account: Account) => {
    setError('')
    try {
      const entries = await api.get<AuditEntry[]>(`/accounts/${encodeURIComponent(account.id)}/audit`)
      setAudit({ account, entries })
    } catch (reason) { setError(errorMessage(reason)) }
  }

  const exportCsv = async () => {
    const params = new URLSearchParams()
    if (appliedSearch) params.set('search', appliedSearch)
    if (groupFilter) params.set('accountGroupId', groupFilter)
    if (typeFilter) params.set('type', typeFilter)
    if (statusFilter !== 'all') params.set('isActive', String(statusFilter === 'active'))
    try {
      const csv = await api.get<string>(`/accounts/export${params.size ? `?${params.toString()}` : ''}`)
      download(new Blob([csv], { type: 'text/csv;charset=utf-8' }), 'chart-of-accounts.csv')
      setError('')
    } catch (reason) { setError(errorMessage(reason)) }
  }

  const exportExcel = async () => {
    const params = new URLSearchParams()
    if (appliedSearch) params.set('search', appliedSearch)
    if (groupFilter) params.set('accountGroupId', groupFilter)
    if (typeFilter) params.set('type', typeFilter)
    if (statusFilter !== 'all') params.set('isActive', String(statusFilter === 'active'))
    try {
      const csv = await api.get<string>(`/accounts/export${params.size ? `?${params.toString()}` : ''}`)
      const bytes = createWorkbook(parseCsv(csv))
      const buffer = new ArrayBuffer(bytes.byteLength)
      new Uint8Array(buffer).set(bytes)
      download(new Blob([buffer], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }), 'chart-of-accounts.xlsx')
      setError('')
    } catch (reason) { setError(errorMessage(reason)) }
  }

  const closeImport = () => {
    setImportOpen(false)
    setFileName('')
    setHeaders([])
    setRawRows([])
    setPreview(null)
    if (importInput.current) importInput.current.value = ''
  }

  const readImportFile = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    if (!file) return
    setError('')
    setNotice('')
    setPreview(null)
    try {
      const rows = file.name.toLowerCase().endsWith('.csv')
        ? parseCsv(await file.text())
        : await readWorkbook(file)
      if (rows.length < 2) throw new Error('The selected file must include a header row and at least one ledger row.')
      const [head, ...data] = rows
      const nextHeaders = head.map((value, index) => value.trim() || `Column ${index + 1}`)
      setHeaders(nextHeaders)
      setRawRows(data)
      setFileName(file.name)
      setMapping({
        code: guessColumn(nextHeaders, ['ledgercode', 'accountcode', 'code']),
        name: guessColumn(nextHeaders, ['ledgername', 'accountname', 'name']),
        parentGroup: guessColumn(nextHeaders, ['parentgroup', 'accountgroup', 'group']),
        ledgerType: guessColumn(nextHeaders, ['ledgertype', 'accounttype', 'type']),
        activeStatus: guessColumn(nextHeaders, ['activestatus', 'active', 'status']),
      })
    } catch (reason) { setError(errorMessage(reason)) }
  }

  const makeImportRows = (): ImportRow[] => {
    const indexOf = (header: string) => headers.indexOf(header)
    const nameIndex = indexOf(mapping.name)
    const groupIndex = indexOf(mapping.parentGroup)
    const typeIndex = indexOf(mapping.ledgerType)
    const activeIndex = indexOf(mapping.activeStatus)
    const codeIndex = indexOf(mapping.code)
    if ([nameIndex, groupIndex, typeIndex, activeIndex].some(index => index < 0))
      throw new Error('Map Ledger Name, Parent Group, Ledger Type, and Active Status before previewing.')
    return rawRows.map((row, index) => ({
      rowNumber: index + 2,
      code: codeIndex < 0 ? null : row[codeIndex]?.trim() || null,
      name: row[nameIndex]?.trim() ?? '',
      parentGroup: row[groupIndex]?.trim() ?? '',
      ledgerType: row[typeIndex]?.trim() ?? '',
      activeStatus: row[activeIndex]?.trim() ?? '',
    }))
  }

  const previewImport = async () => {
    setImportBusy(true)
    setError('')
    try {
      setPreview(await api.post<ImportPreview>('/accounts/import/preview', makeImportRows()))
    } catch (reason) { setError(errorMessage(reason)) }
    finally { setImportBusy(false) }
  }

  const applyImport = async () => {
    if (!preview || preview.invalidRows > 0) return
    setImportBusy(true)
    setError('')
    try {
      const result = await api.post<ImportPreview>('/accounts/import', makeImportRows())
      setNotice(`${result.validRows} ledger account${result.validRows === 1 ? '' : 's'} imported successfully.`)
      closeImport()
      setRefresh(value => value + 1)
    } catch (reason) { setError(errorMessage(reason)) }
    finally { setImportBusy(false) }
  }

  const firstItem = accounts.totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const lastItem = Math.min(page * pageSize, accounts.totalCount)
  const firstGroup = groupPageData.totalCount === 0 ? 0 : (groupPage - 1) * groupPageSize + 1
  const lastGroup = Math.min(groupPage * groupPageSize, groupPageData.totalCount)

  return <div className="mx-auto max-w-[1600px] space-y-5">
    <header className="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p className="text-xs text-slate-500">Accounting &gt; Chart of Accounts</p>
        <h1 className="mt-1 flex items-center gap-2 text-2xl font-bold tracking-tight text-slate-900"><Landmark size={23} className="text-blue-600" />Chart of Accounts</h1>
        <p className="mt-1 text-sm text-slate-500">Manage account groups and ledger accounts for your company.</p>
      </div>
      {activeTab === 'ledgers' && <div className="flex flex-wrap gap-2">
        <input ref={importInput} type="file" accept=".csv,.xlsx" className="hidden" onChange={event => void readImportFile(event)} />
        <Button size="sm" variant="outline" onClick={() => { setImportOpen(true); setError('') }}><ArrowUpFromLine size={15} /> Import</Button>
        <Button size="sm" variant="outline" onClick={() => void exportCsv()}><ArrowDownToLine size={15} /> CSV</Button>
        <Button size="sm" variant="outline" onClick={() => void exportExcel()}><ArrowDownToLine size={15} /> Excel</Button>
        <Button size="sm" onClick={clearForm}><Plus size={15} /> New Ledger</Button>
      </div>}
    </header>

    <div role="tablist" aria-label="Chart of Accounts sections" className="flex border-b border-slate-200">
      <button type="button" role="tab" aria-selected={activeTab === 'groups'} onClick={() => { setActiveTab('groups'); setError('') }} className={`border-b-2 px-4 py-3 text-sm font-medium ${activeTab === 'groups' ? 'border-blue-600 text-blue-700' : 'border-transparent text-slate-500 hover:text-slate-800'}`}>
        Account Groups
      </button>
      <button type="button" role="tab" aria-selected={activeTab === 'ledgers'} onClick={() => { setActiveTab('ledgers'); setError('') }} className={`border-b-2 px-4 py-3 text-sm font-medium ${activeTab === 'ledgers' ? 'border-blue-600 text-blue-700' : 'border-transparent text-slate-500 hover:text-slate-800'}`}>
        Ledger Accounts
      </button>
    </div>

    {error && <p role="alert" className="flex items-start gap-2 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700"><CircleAlert size={17} className="mt-0.5 shrink-0" />{error}</p>}
    {notice && <p role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700">{notice}</p>}

    {activeTab === 'groups' && <div className="grid items-start gap-5 xl:grid-cols-[minmax(280px,0.3fr)_minmax(0,0.7fr)]">
      <section className="rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
          <div><h2 className="text-base font-semibold text-slate-900">{groupForm.id ? 'Edit Account Group' : 'Create Account Group'}</h2><p className="mt-0.5 text-xs text-slate-500">Organize ledgers within an account type.</p></div>
          <button type="button" onClick={clearGroupForm} className="text-xs font-medium text-slate-600 hover:text-slate-900"><RotateCcw size={14} className="mr-1 inline" />Clear</button>
        </div>
        <form onSubmit={event => void submitGroup(event)} className="space-y-4 p-4">
          <label className={labelClass}>Group Code *
            <input className={inputClass} value={groupForm.code} disabled={editingSystemGroup} onChange={event => {
              const code = event.target.value
              setGroupCodeEdited(Boolean(code.trim()))
              updateGroupForm({ code })
            }} maxLength={32} required />
            {groupFieldErrors.code && <span className="mt-1 block text-xs font-normal text-rose-700">{groupFieldErrors.code}</span>}
            <span className="mt-1 block text-[11px] font-normal text-slate-500">{groupForm.id ? 'Manual changes are checked for duplicates.' : 'Suggested from the group name and parent; editable if needed.'}</span>
          </label>
          <label className={labelClass}>Group Name *
            <input className={inputClass} value={groupForm.name} onChange={event => updateGroupForm({ name: event.target.value, code: groupForm.id ? groupForm.code : '' })} maxLength={128} required />
            {groupFieldErrors.name && <span className="mt-1 block text-xs font-normal text-rose-700">{groupFieldErrors.name}</span>}
          </label>
          <label className={labelClass}>Parent Group{groupForm.id && !groupForm.parentGroupId ? '' : ' *'}
            <input
              className={inputClass}
              list="account-group-parent-options"
              value={groupParentSearch}
              disabled={editingSystemGroup}
              onChange={event => {
                const value = event.target.value
                const selected = groupParentOptions.find(item => groupLabel(item) === value)
                setGroupParentSearch(value)
                setGroupCodeEdited(false)
                updateGroupForm({ parentGroupId: selected?.id ?? '', code: '' })
              }}
              maxLength={160}
              required={!groupForm.id || Boolean(groupForm.parentGroupId)}
              placeholder="Search code or group name"
            />
            <datalist id="account-group-parent-options">
              {groupParentOptions.map(group => <option key={group.id} value={groupLabel(group)} />)}
            </datalist>
            {groupFieldErrors.parentGroupId && <span className="mt-1 block text-xs font-normal text-rose-700">{groupFieldErrors.parentGroupId}</span>}
          </label>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={groupForm.isActive} disabled={editingSystemGroup} onChange={event => updateGroupForm({ isActive: event.target.checked})} />
            Active
          </label>
          <div className="flex justify-end gap-2 border-t border-slate-100 pt-4">
            <Button type="button" variant="outline" size="sm" onClick={clearGroupForm}>Clear</Button>
            <Button type="submit" size="sm" disabled={groupSaving || groupsLoading || !groupForm.code.trim()}><Save size={15} />{groupSaving ? 'Saving...' : groupForm.id ? 'Update Group' : 'Save Group'}</Button>
          </div>
        </form>
      </section>

      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
          <div><h2 className="text-base font-semibold text-slate-900">Account Groups</h2><p className="mt-0.5 text-xs text-slate-500">{groupPageData.totalCount} account group{groupPageData.totalCount === 1 ? '' : 's'}</p></div>
          <div className="flex flex-wrap items-center gap-2">
            <label className="relative">
              <Search size={14} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
              <input value={groupQuery} onChange={event => setGroupQuery(event.target.value)} placeholder="Search code or group name" className="h-9 w-56 rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
            </label>
            <Button size="sm" onClick={clearGroupForm}><Plus size={15} /> New Group</Button>
          </div>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[760px] text-left text-sm">
            <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr>
              <th className="px-3 py-3" aria-label="Expand or collapse" />
              <th className="px-3 py-3">Group Code</th><th className="px-3 py-3">Group Name</th><th className="px-3 py-3">Parent Group</th><th className="px-3 py-3">Account Type</th><th className="px-3 py-3">Status</th><th className="px-3 py-3 text-right">Actions</th>
            </tr></thead>
            <tbody className="divide-y divide-slate-100">
              {groupLoading && <tr><td colSpan={7} className="px-4 py-12 text-center text-sm text-slate-500">Loading account groups...</td></tr>}
              {!groupLoading && visibleGroupRows.map(({ group, depth }) => <tr key={group.id} className="hover:bg-slate-50/70">
                <td className="w-10 px-3 py-2">
                  {group.children.length > 0 && <button type="button" aria-label={`${collapsedGroupIds.has(group.id) ? 'Expand' : 'Collapse'} ${group.name}`} onClick={() => setCollapsedGroupIds(current => {
                    const next = new Set(current)
                    if (next.has(group.id)) next.delete(group.id)
                    else next.add(group.id)
                    return next
                  })} className="rounded p-1 text-slate-500 hover:bg-slate-100">
                    {collapsedGroupIds.has(group.id) && !appliedGroupSearch ? <ChevronRight size={15} /> : <ChevronDown size={15} />}
                  </button>}
                </td>
                <td className="px-3 py-2 font-mono text-xs font-semibold text-slate-700">{group.code}</td>
                <td className="px-3 py-2">
                  <span className="flex items-center gap-2 font-medium text-slate-900" style={{ paddingInlineStart: `${depth * 18}px` }}><FolderClosed size={15} className="shrink-0 text-amber-500" />{group.name}{group.isSystemRequired && <span title="System-required group" className="inline-flex text-indigo-600"><ShieldCheck size={13} /></span>}</span>
                </td>
                <td className="px-3 py-2 text-slate-600">{group.parentGroupName ?? '—'}</td>
                <td className="px-3 py-2"><span className={`rounded-full px-2 py-1 text-[10px] font-semibold ${classificationStyle(group.classification)}`}>{group.classification}</span></td>
                <td className="px-3 py-2"><span className={`rounded-full px-2 py-1 text-[10px] font-medium ${group.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{group.isActive ? 'Active' : 'Inactive'}</span></td>
                <td className="px-3 py-2 text-right"><div className="inline-flex items-center gap-3">
                  <button type="button" onClick={() => editGroup(group)} className="text-xs font-medium text-blue-700 hover:underline">Edit</button>
                  {group.isActive && <button type="button" disabled={group.isSystemRequired} onClick={() => void deactivateGroup(group)} className="text-xs font-medium text-rose-700 hover:underline disabled:cursor-not-allowed disabled:opacity-40">Deactivate</button>}
                </div></td>
              </tr>)}
              {!groupLoading && visibleGroupRows.length === 0 && <tr><td colSpan={7} className="px-4 py-14 text-center text-sm text-slate-500"><FolderClosed size={22} className="mx-auto mb-2 text-slate-400" />No account groups match this search.</td></tr>}
            </tbody>
          </table>
        </div>
        <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 px-4 py-3 text-xs text-slate-500">
          <span>Showing {firstGroup}–{lastGroup} of {groupPageData.totalCount}</span>
          <div className="flex items-center gap-2">
            <label className="flex items-center gap-1.5">Rows
              <select aria-label="Group page size" value={groupPageSize} onChange={event => { setGroupPageSize(Number(event.target.value)); setGroupPage(1) }} className="h-8 rounded border border-slate-300 bg-white px-2">
                {pageSizes.map(size => <option key={size} value={size}>{size}</option>)}
              </select>
            </label>
            <button type="button" disabled={groupPage <= 1 || groupLoading} onClick={() => setGroupPage(current => current - 1)} className="rounded border border-slate-300 px-2 py-1 disabled:opacity-40">Previous</button>
            <span>Page {groupPageData.totalPages === 0 ? 0 : groupPage} of {groupPageData.totalPages}</span>
            <button type="button" disabled={groupPage >= groupPageData.totalPages || groupLoading} onClick={() => setGroupPage(current => current + 1)} className="rounded border border-slate-300 px-2 py-1 disabled:opacity-40">Next</button>
          </div>
        </footer>
      </section>
    </div>}

    {activeTab === 'ledgers' && <div className="grid items-start gap-5 xl:grid-cols-[minmax(300px,0.32fr)_minmax(0,0.68fr)]">
      <section className="rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
          <div><h2 className="text-base font-semibold text-slate-900">{form.id ? 'Edit Ledger' : 'Ledger Entry'}</h2><p className="mt-0.5 text-xs text-slate-500">Ledger details and posting group.</p></div>
          <button type="button" onClick={clearForm} className="text-xs font-medium text-slate-600 hover:text-slate-900"><RotateCcw size={14} className="mr-1 inline" />Clear</button>
        </div>
        <form onSubmit={event => void submitAccount(event)} className="space-y-4 p-4">
          <label className={labelClass}>Ledger Code *
            <input className={inputClass} value={form.code} disabled={editingSystemAccount} onChange={event => { setCodeEdited(true); updateForm({ code: event.target.value }) }} maxLength={32} required />
            <span className="mt-1 block text-[11px] font-normal text-slate-500">{form.id ? 'Code changes are audited.' : 'Suggested from the selected posting group; editable if needed.'}</span>
          </label>
          <label className={labelClass}>Ledger Name *
            <input className={inputClass} value={form.name} disabled={editingSystemAccount} onChange={event => updateForm({ name: event.target.value })} maxLength={200} required />
          </label>
          <label className={labelClass}>Parent Group *
            <select className={inputClass} value={form.accountGroupId} disabled={groupsLoading || editingSystemAccount} onChange={event => {
              setCodeEdited(false)
              updateForm({ accountGroupId: event.target.value, code: '' })
            }} required>
              <option value="">Select a posting group</option>
            {groupOptions.filter(({ group }) => postingGroupIds.has(group.id))
              .map(({ group, label }) => <option key={group.id} value={group.id}>{label} · {group.classification}</option>)}
            </select>
          </label>
          <label className={labelClass}>Description
            <textarea className={`${inputClass} min-h-20 py-2`} value={form.description} onChange={event => updateForm({ description: event.target.value })} maxLength={512} />
          </label>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={form.isActive} disabled={editingSystemAccount} onChange={event => updateForm({ isActive: event.target.checked })} />
            Active
          </label>
          <div className="flex justify-end gap-2 border-t border-slate-100 pt-4">
            <Button type="button" variant="outline" size="sm" onClick={clearForm}>Clear</Button>
            <Button type="submit" size="sm" disabled={saving || groupsLoading || postingGroups.length === 0}><Save size={15} />{saving ? 'Saving...' : form.id ? 'Update Ledger' : 'Save Ledger'}</Button>
          </div>
        </form>
      </section>

      <section className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
          <div><h2 className="text-base font-semibold text-slate-900">Chart of Accounts</h2><p className="mt-0.5 text-xs text-slate-500">{accounts.totalCount} ledger account{accounts.totalCount === 1 ? '' : 's'}</p></div>
          <div className="flex flex-wrap items-center gap-2">
            <label className="relative">
              <Search size={14} className="absolute start-3 top-1/2 -translate-y-1/2 text-slate-400" />
              <input value={query} onChange={event => setQuery(event.target.value)} placeholder="Search code, name, or group" className="h-9 w-56 rounded-lg border border-slate-300 ps-9 pe-3 text-xs outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" />
            </label>
            <select aria-label="Filter by account group" value={groupFilter} onChange={event => { setGroupFilter(event.target.value); setPage(1) }} className="h-9 max-w-48 rounded-lg border border-slate-300 bg-white px-2 text-xs">
              <option value="">All Parent Groups</option>{groupOptions.filter(({ group }) => postingGroupIds.has(group.id)).map(({ group, label }) => <option key={group.id} value={group.id}>{label}</option>)}
            </select>
            <select aria-label="Filter by ledger type" value={typeFilter} onChange={event => { setTypeFilter(event.target.value); setPage(1) }} className="h-9 rounded-lg border border-slate-300 bg-white px-2 text-xs">
              <option value="">All Types</option>{classifications.map(type => <option key={type}>{type}</option>)}
            </select>
            <select aria-label="Filter by account status" value={statusFilter} onChange={event => { setStatusFilter(event.target.value as typeof statusFilter); setPage(1) }} className="h-9 rounded-lg border border-slate-300 bg-white px-2 text-xs">
              <option value="all">All Statuses</option><option value="active">Active</option><option value="inactive">Inactive</option>
            </select>
          </div>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[760px] text-left text-sm">
            <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wide text-slate-600"><tr>
              <th className="px-4 py-3">Ledger Code</th><th className="px-4 py-3">Ledger Name</th><th className="px-4 py-3">Parent Group</th><th className="px-4 py-3">Ledger Type</th><th className="px-4 py-3">Status</th><th className="px-4 py-3 text-right">Actions</th>
            </tr></thead>
            <tbody className="divide-y divide-slate-100">
              {loading && <tr><td colSpan={6} className="px-4 py-12 text-center text-sm text-slate-500">Loading ledger accounts...</td></tr>}
              {!loading && accounts.items.map(account => <tr key={account.id} className="hover:bg-slate-50/70">
                <td className="px-4 py-3 font-mono text-xs font-semibold text-slate-700">{account.code}</td>
                <td className="px-4 py-3"><span className="font-medium text-slate-900">{account.name}</span>{account.isSystemRequired && <span title="System-required ledger" className="ml-1 inline-flex align-middle text-indigo-600"><ShieldCheck size={13} /></span>}</td>
                <td className="px-4 py-3 text-slate-600">{account.accountGroupName}</td>
                <td className="px-4 py-3"><span className={`rounded-full px-2 py-1 text-[10px] font-semibold ${classificationStyle(account.type)}`}>{account.type}</span></td>
                <td className="px-4 py-3"><span className={`rounded-full px-2 py-1 text-[10px] font-medium ${account.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-500'}`}>{account.isActive ? 'Active' : 'Inactive'}</span></td>
                <td className="px-4 py-3 text-right"><div className="inline-flex items-center gap-3">
                  <button type="button" onClick={() => editAccount(account)} className="text-xs font-medium text-blue-700 hover:underline">Edit</button>
                  <button type="button" onClick={() => void showAudit(account)} className="text-xs font-medium text-slate-600 hover:underline">History</button>
                  {account.isActive && <button type="button" disabled={account.isSystemRequired} onClick={() => void deactivate(account)} className="text-xs font-medium text-rose-700 hover:underline disabled:cursor-not-allowed disabled:opacity-40">Deactivate</button>}
                </div></td>
              </tr>)}
              {!loading && accounts.items.length === 0 && <tr><td colSpan={6} className="px-4 py-14 text-center text-sm text-slate-500"><FileText size={22} className="mx-auto mb-2 text-slate-400" />No ledger accounts match these filters.</td></tr>}
            </tbody>
          </table>
        </div>
        <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 px-4 py-3 text-xs text-slate-500">
          <span>Showing {firstItem}–{lastItem} of {accounts.totalCount}</span>
          <div className="flex items-center gap-2">
            <label className="flex items-center gap-1.5">Rows
              <select aria-label="Page size" value={pageSize} onChange={event => { setPageSize(Number(event.target.value)); setPage(1) }} className="h-8 rounded border border-slate-300 bg-white px-2">
                {pageSizes.map(size => <option key={size} value={size}>{size}</option>)}
              </select>
            </label>
            <button type="button" disabled={page <= 1 || loading} onClick={() => setPage(current => current - 1)} className="rounded border border-slate-300 px-2 py-1 disabled:opacity-40">Previous</button>
            <span>Page {accounts.totalPages === 0 ? 0 : page} of {accounts.totalPages}</span>
            <button type="button" disabled={page >= accounts.totalPages || loading} onClick={() => setPage(current => current + 1)} className="rounded border border-slate-300 px-2 py-1 disabled:opacity-40">Next</button>
          </div>
        </footer>
      </section>
    </div>}

    {importOpen && <div className="fixed inset-0 z-50 overflow-y-auto bg-slate-950/40 p-3 sm:p-6">
      <section role="dialog" aria-modal="true" aria-labelledby="coa-import-title" className="mx-auto my-6 max-w-5xl overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-xl">
        <header className="flex items-start justify-between border-b border-slate-200 px-5 py-4">
          <div><h2 id="coa-import-title" className="font-semibold text-slate-900">Import Ledger Accounts</h2><p className="mt-1 text-xs text-slate-500">Upload CSV or Excel, map columns, then review validation before importing.</p></div>
          <button type="button" onClick={closeImport} className="rounded p-1 text-slate-500 hover:bg-slate-100" aria-label="Close import dialog"><X size={18} /></button>
        </header>
        <div className="space-y-4 p-5">
          <div className="flex flex-wrap items-center gap-3">
            <Button size="sm" variant="outline" onClick={() => importInput.current?.click()}><ArrowUpFromLine size={15} />Choose CSV / XLSX</Button>
            <span className="text-sm text-slate-600">{fileName || 'No file selected'}</span>
            <span className="text-xs text-slate-500">Required columns: Ledger Name, Parent Group, Ledger Type, Active Status. Ledger Code is optional.</span>
          </div>
          {headers.length > 0 && <>
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
              {([
                ['code', 'Ledger Code', false],
                ['name', 'Ledger Name', true],
                ['parentGroup', 'Parent Group', true],
                ['ledgerType', 'Ledger Type', true],
                ['activeStatus', 'Active Status', true],
              ] as const).map(([field, label, required]) => <label key={field} className={labelClass}>{label}{required ? ' *' : ''}
                <select className={inputClass} value={mapping[field]} required={required} onChange={event => { setMapping(current => ({ ...current, [field]: event.target.value })); setPreview(null) }}>
                  {!required && <option value="">Auto-generate</option>}
                  {headers.map(header => <option key={header} value={header}>{header}</option>)}
                </select>
              </label>)}
            </div>
            <div className="flex flex-wrap items-center justify-between gap-2 border-t border-slate-100 pt-4">
              <span className="text-xs text-slate-500">{rawRows.length} data rows detected</span>
              <Button size="sm" disabled={importBusy} onClick={() => void previewImport()}>{importBusy ? 'Validating...' : 'Preview Import'}</Button>
            </div>
          </>}
          {preview && <div className="space-y-3">
            <div className={`rounded-lg border px-3 py-2 text-sm ${preview.invalidRows ? 'border-amber-200 bg-amber-50 text-amber-900' : 'border-emerald-200 bg-emerald-50 text-emerald-800'}`}>
              {preview.validRows} valid · {preview.invalidRows} invalid · {preview.totalRows} total. No existing records are overwritten.
            </div>
            <div className="max-h-[45vh] overflow-auto rounded-lg border border-slate-200">
              <table className="w-full min-w-[700px] text-left text-xs">
                <thead className="sticky top-0 bg-slate-50 text-slate-600"><tr>{['Row', 'Code', 'Ledger Name', 'Parent Group', 'Type', 'Validation'].map(item => <th key={item} className="px-3 py-2">{item}</th>)}</tr></thead>
                <tbody className="divide-y divide-slate-100">
                  {preview.rows.map(row => <tr key={row.rowNumber} className={row.errors.length ? 'bg-red-50/50' : ''}>
                    <td className="px-3 py-2">{row.rowNumber}</td><td className="px-3 py-2 font-mono">{row.code || 'Auto'}</td><td className="px-3 py-2">{row.name}</td><td className="px-3 py-2">{row.parentGroup}</td><td className="px-3 py-2">{row.type ?? '-'}</td><td className="px-3 py-2 text-rose-700">{row.errors.join(' ') || 'Ready'}</td>
                  </tr>)}
                </tbody>
              </table>
            </div>
          </div>}
        </div>
        <footer className="flex justify-end gap-2 border-t border-slate-200 bg-slate-50 px-5 py-4">
          <Button size="sm" variant="outline" onClick={closeImport}>Cancel</Button>
          <Button size="sm" disabled={!preview || preview.invalidRows > 0 || importBusy} onClick={() => void applyImport()}><ArrowUpFromLine size={15} />{importBusy ? 'Importing...' : `Import ${preview?.validRows ?? 0} rows`}</Button>
        </footer>
      </section>
    </div>}

    {audit && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/40 p-3">
      <section role="dialog" aria-modal="true" aria-labelledby="coa-audit-title" className="w-full max-w-2xl overflow-hidden rounded-2xl bg-white shadow-xl">
        <header className="flex items-center justify-between border-b border-slate-200 px-5 py-4">
          <div><h2 id="coa-audit-title" className="font-semibold text-slate-900">Ledger History</h2><p className="mt-1 text-xs text-slate-500">{audit.account.code} · {audit.account.name}</p></div>
          <button type="button" onClick={() => setAudit(null)} className="rounded p-1 text-slate-500 hover:bg-slate-100" aria-label="Close audit history"><X size={18} /></button>
        </header>
        <div className="max-h-[65vh] divide-y divide-slate-100 overflow-y-auto p-5">
          {audit.entries.map(entry => <article key={entry.id} className="py-3 first:pt-0">
            <div className="flex flex-wrap justify-between gap-2"><span className="text-sm font-semibold text-slate-800">{entry.action}</span><time className="text-xs text-slate-500">{new Date(entry.createdAt).toLocaleString()}</time></div>
            <p className="mt-1 text-xs text-slate-500">Changed by {entry.changedByUserId ?? 'System'}</p>
            {(entry.beforeJson || entry.afterJson) && <pre className="mt-2 overflow-auto rounded bg-slate-50 p-2 text-[10px] text-slate-600">{JSON.stringify({ before: entry.beforeJson ? JSON.parse(entry.beforeJson) : null, after: entry.afterJson ? JSON.parse(entry.afterJson) : null }, null, 2)}</pre>}
          </article>)}
          {audit.entries.length === 0 && <p className="text-sm text-slate-500">No audit entries recorded.</p>}
        </div>
        <footer className="flex justify-end border-t border-slate-200 bg-slate-50 px-5 py-3"><Button size="sm" variant="outline" onClick={() => setAudit(null)}>Close</Button></footer>
      </section>
    </div>}
  </div>
}

function download(blob: Blob, name: string) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = name
  link.click()
  URL.revokeObjectURL(url)
}

async function readWorkbook(file: File): Promise<string[][]> {
  if (!file.name.toLowerCase().endsWith('.xlsx')) throw new Error('Select a .csv or .xlsx file.')
  const files = unzipSync(new Uint8Array(await file.arrayBuffer()))
  const workbookXml = files['xl/workbook.xml']
  const relationshipsXml = files['xl/_rels/workbook.xml.rels']
  if (!workbookXml || !relationshipsXml) throw new Error('The selected file is not a valid Excel workbook.')
  const workbookDocument = new DOMParser().parseFromString(new TextDecoder().decode(workbookXml), 'application/xml')
  const relationshipsDocument = new DOMParser().parseFromString(new TextDecoder().decode(relationshipsXml), 'application/xml')
  const firstSheet = workbookDocument.getElementsByTagNameNS('*', 'sheet').item(0)
  const relationshipId = firstSheet?.getAttributeNS('http://schemas.openxmlformats.org/officeDocument/2006/relationships', 'id')
  const relationship = Array.from(relationshipsDocument.getElementsByTagNameNS('*', 'Relationship'))
    .find(item => item.getAttribute('Id') === relationshipId)
  const target = relationship?.getAttribute('Target')
  if (!target) throw new Error('The workbook contains no readable worksheet.')
  const sheetPath = target.startsWith('/') ? target.slice(1) : `xl/${target.replace(/^(\.\/)?/, '')}`
  const sheetBytes = files[sheetPath]
  if (!sheetBytes) throw new Error('The first worksheet could not be found in this workbook.')
  const sharedStrings = files['xl/sharedStrings.xml']
  const sharedDocument = sharedStrings
    ? new DOMParser().parseFromString(new TextDecoder().decode(sharedStrings), 'application/xml')
    : null
  const sharedValues = sharedDocument
    ? Array.from(sharedDocument.getElementsByTagNameNS('*', 'si')).map(item =>
      Array.from(item.getElementsByTagNameNS('*', 't')).map(text => text.textContent ?? '').join(''))
    : []
  const sheetDocument = new DOMParser().parseFromString(new TextDecoder().decode(sheetBytes), 'application/xml')
  return Array.from(sheetDocument.getElementsByTagNameNS('*', 'row')).map(rowElement => {
    const cells = Array.from(rowElement.getElementsByTagNameNS('*', 'c'))
    const values: string[] = []
    cells.forEach(cell => {
      const index = columnIndex(cell.getAttribute('r') ?? '')
      const kind = cell.getAttribute('t')
      const value = kind === 'inlineStr'
        ? Array.from(cell.getElementsByTagNameNS('*', 't')).map(text => text.textContent ?? '').join('')
        : cell.getElementsByTagNameNS('*', 'v').item(0)?.textContent ?? ''
      values[index] = kind === 's' ? sharedValues[Number(value)] ?? '' : value
    })
    return values.map(value => value ?? '')
  }).filter(row => row.some(value => value.trim()))
}

function createWorkbook(rows: string[][]): Uint8Array {
  const cellReference = (column: number, row: number) => {
    let letters = ''
    let value = column + 1
    while (value > 0) {
      const remainder = (value - 1) % 26
      letters = String.fromCharCode(65 + remainder) + letters
      value = Math.floor((value - 1) / 26)
    }
    return `${letters}${row}`
  }
  const xmlEscape = (value: string) => value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&apos;')
  const sheetRows = rows.map((row, rowIndex) =>
    `<row r="${rowIndex + 1}">${row.map((value, columnIndex) =>
      `<c r="${cellReference(columnIndex, rowIndex + 1)}" t="inlineStr"><is><t xml:space="preserve">${xmlEscape(value)}</t></is></c>`).join('')}</row>`).join('')
  return zipSync({
    '[Content_Types].xml': strToU8('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>'),
    '_rels/.rels': strToU8('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>'),
    'xl/workbook.xml': strToU8('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Chart of Accounts" sheetId="1" r:id="rId1"/></sheets></workbook>'),
    'xl/_rels/workbook.xml.rels': strToU8('<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>'),
    'xl/worksheets/sheet1.xml': strToU8(`<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>${sheetRows}</sheetData></worksheet>`),
  })
}

function columnIndex(reference: string): number {
  const letters = reference.match(/^[A-Z]+/i)?.[0].toUpperCase() ?? 'A'
  return [...letters].reduce((value, letter) => value * 26 + letter.charCodeAt(0) - 64, 0) - 1
}
