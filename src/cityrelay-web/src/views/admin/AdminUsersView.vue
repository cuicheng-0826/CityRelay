<template>
  <div class="page-container admin-page">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有后台用户列表查看权限（需要 RBAC_MANAGE）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>全部用户</h3>
          <el-button :loading="loading" @click="load">刷新</el-button>
        </div>

        <el-form :inline="true" @submit.prevent>
          <el-form-item label="关键字">
            <el-input
              v-model="filters.keyword"
              placeholder="用户编号 / 昵称 / 完整手机号或邮箱"
              clearable
              style="width: 280px"
              @keyup.enter="search"
            />
          </el-form-item>
          <el-form-item label="账户状态">
            <el-select v-model="filters.userStatus" placeholder="全部" clearable style="width: 130px">
              <el-option
                v-for="(label, value) in UserStatusLabels"
                :key="value"
                :label="label"
                :value="Number(value)"
              />
            </el-select>
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="loading" @click="search">查询</el-button>
            <el-button @click="resetFilters">重置</el-button>
          </el-form-item>
        </el-form>

        <div class="muted list-tip">
          登录身份以脱敏形式展示；搜索手机号 / 邮箱需输入完整值（按服务端摘要精确匹配）。正常账户可禁用或注销，禁用账户可恢复正常或注销；注销不可恢复，已注销账户不可变更。
        </div>

        <el-table v-loading="loading" :data="items" border @sort-change="onSortChange">
          <el-table-column prop="id" label="ID" width="80" sortable="custom" />
          <el-table-column prop="userNo" label="用户编号" min-width="200" show-overflow-tooltip sortable="custom" />
          <el-table-column prop="nickname" label="昵称" width="140" show-overflow-tooltip sortable="custom" />
          <el-table-column label="登录身份（脱敏）" min-width="230">
            <template #default="{ row }">
              <template v-if="row.identities.length">
                <el-tag
                  v-for="(identity, index) in row.identities"
                  :key="index"
                  size="small"
                  class="identity-tag"
                  :type="identity.isVerified ? 'success' : 'info'"
                >
                  {{ identity.providerCode }}：{{ identity.maskedValue }}
                </el-tag>
              </template>
              <span v-else class="muted">未绑定</span>
            </template>
          </el-table-column>
          <el-table-column label="账户状态" width="100">
            <template #default="{ row }">
              <el-tag :type="statusTag(row.userStatus)" size="small">
                {{ labelOf(UserStatusLabels, row.userStatus) }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="后台角色" width="150">
            <template #default="{ row }">
              <template v-if="row.roleCodes.length">
                <el-tag
                  v-for="code in row.roleCodes"
                  :key="code"
                  size="small"
                  type="warning"
                  class="role-tag"
                >
                  {{ roleLabel(code) }}
                </el-tag>
              </template>
              <span v-else class="muted">无</span>
            </template>
          </el-table-column>
          <el-table-column prop="createdAt" label="注册时间" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
          </el-table-column>
          <el-table-column prop="lastLoginAt" label="最近登录" width="160" sortable="custom">
            <template #default="{ row }">{{ formatDateTime(row.lastLoginAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="170" fixed="right">
            <template #default="{ row }">
              <template v-if="row.userStatus === UserStatus.Normal">
                <el-button
                  link
                  type="warning"
                  size="small"
                  :loading="changingId === row.id"
                  :disabled="isSelf(row)"
                  :title="isSelf(row) ? '不能禁用当前登录的账户' : ''"
                  @click="changeStatus(row, UserStatus.Disabled)"
                >
                  禁用
                </el-button>
                <el-button
                  link
                  type="danger"
                  size="small"
                  :loading="changingId === row.id"
                  :disabled="isSelf(row)"
                  :title="isSelf(row) ? '不能注销当前登录的账户' : ''"
                  @click="changeStatus(row, UserStatus.Cancelled)"
                >
                  注销
                </el-button>
              </template>
              <template v-else-if="row.userStatus === UserStatus.Disabled">
                <el-button
                  link
                  type="primary"
                  size="small"
                  :loading="changingId === row.id"
                  @click="changeStatus(row, UserStatus.Normal)"
                >
                  恢复正常
                </el-button>
                <el-button
                  link
                  type="danger"
                  size="small"
                  :loading="changingId === row.id"
                  @click="changeStatus(row, UserStatus.Cancelled)"
                >
                  注销
                </el-button>
              </template>
              <span v-else class="muted">不可变更</span>
            </template>
          </el-table-column>
        </el-table>

        <div class="pagination-bar">
          <el-pagination
            v-model:current-page="pageNumber"
            v-model:page-size="pageSize"
            :total="total"
            :page-sizes="[10, 20, 50, 100]"
            layout="total, sizes, prev, pager, next"
            @current-change="load"
            @size-change="onSizeChange"
          />
        </div>
      </template>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { changeUserStatusApi, getAdminUsersApi } from '@/api'
import { useAuthStore } from '@/stores/auth'
import {
  PermissionCodes,
  UserStatus,
  UserStatusLabels,
  labelOf
} from '@/types/enums'
import type { AdminUserListItemDto } from '@/types/models'
import { formatDateTime } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.RbacManage))

const loading = ref(false)
const items = ref<AdminUserListItemDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)
const sortBy = ref('id')
const sortOrder = ref<'asc' | 'desc'>('desc')
const changingId = ref<number | null>(null)

function isSelf(row: AdminUserListItemDto): boolean {
  return auth.user?.userId === row.id
}

const actionTexts: Record<number, string> = {
  [UserStatus.Disabled]: '禁用',
  [UserStatus.Normal]: '恢复正常',
  [UserStatus.Cancelled]: '注销'
}

const actionTips: Record<number, string> = {
  [UserStatus.Disabled]: '禁用后该用户无法登录，已签发令牌立即失效。',
  [UserStatus.Normal]: '恢复正常后该用户可重新登录。',
  [UserStatus.Cancelled]:
    '注销后该用户无法登录且不可恢复，已签发令牌立即失效，原登录身份不能再次注册。'
}

async function changeStatus(row: AdminUserListItemDto, targetStatus: number): Promise<void> {
  const actionText = actionTexts[targetStatus] ?? '变更状态'
  try {
    await ElMessageBox.confirm(
      `确认${actionText}用户「${row.nickname}」（${row.userNo}）吗？` +
        (actionTips[targetStatus] ?? ''),
      `用户状态变更：${actionText}`,
      {
        type: 'warning',
        confirmButtonText: `确认${actionText}`,
        cancelButtonText: '取消',
        confirmButtonClass: targetStatus === UserStatus.Cancelled ? 'el-button--danger' : ''
      }
    )
  } catch {
    return
  }

  changingId.value = row.id
  try {
    await changeUserStatusApi(row.id, targetStatus, row.rowVersion)
    ElMessage.success(`已${actionText}用户「${row.nickname}」`)
    await load()
  } catch {
    // 错误提示由接口拦截器统一给出，刷新列表以同步最新 RowVersion。
    await load()
  } finally {
    changingId.value = null
  }
}

const filters = reactive({
  keyword: '',
  userStatus: null as number | null
})

const roleLabels: Record<string, string> = {
  PLATFORM_ADMIN: '平台管理员',
  PLATFORM_AUDITOR: '平台审核员'
}

function roleLabel(code: string): string {
  return roleLabels[code] ?? code
}

function statusTag(status: number): 'success' | 'warning' | 'info' {
  if (status === UserStatus.Normal) return 'success'
  if (status === UserStatus.Disabled) return 'warning'
  return 'info'
}

onMounted(async () => {
  await auth.loadPermissions()
  if (allowed.value) {
    await load()
  }
})

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getAdminUsersApi({
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      keyword: filters.keyword.trim(),
      userStatus: filters.userStatus,
      sortBy: sortBy.value,
      sortOrder: sortOrder.value
    })
    items.value = result.items
    total.value = result.totalCount
    if (items.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    items.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.keyword = ''
  filters.userStatus = null
  sortBy.value = 'id'
  sortOrder.value = 'desc'
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function onSortChange({ prop, order }: { prop: string | null; order: string | null }): void {
  if (!prop || !order) {
    sortBy.value = 'id'
    sortOrder.value = 'desc'
  } else {
    sortBy.value = prop
    sortOrder.value = order === 'ascending' ? 'asc' : 'desc'
  }
  pageNumber.value = 1
  void load()
}
</script>

<style scoped>
.list-tip {
  margin-bottom: 10px;
  font-size: 12px;
}

.identity-tag,
.role-tag {
  margin: 2px 4px 2px 0;
}
</style>
