<template>
  <div class="page-container">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有角色权限管理权限（需要 RBAC_MANAGE）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>角色权限</h3>
        </div>

        <el-tabs v-model="activeTab">
          <!-- 角色管理 -->
          <el-tab-pane label="角色管理" name="roles">
            <div class="toolbar">
              <el-button type="primary" @click="openCreateRole">新建角色</el-button>
              <el-button :loading="rolesLoading" @click="loadRoles">刷新</el-button>
            </div>
            <el-table v-loading="rolesLoading" :data="roles" border>
              <el-table-column prop="roleCode" label="角色编码" width="180" />
              <el-table-column prop="roleName" label="角色名称" width="150" />
              <el-table-column label="说明" min-width="180" show-overflow-tooltip>
                <template #default="{ row }">{{ row.description ?? '-' }}</template>
              </el-table-column>
              <el-table-column label="类型" width="100">
                <template #default="{ row }">
                  <el-tag :type="row.isSystem ? 'info' : 'primary'" size="small">
                    {{ row.isSystem ? '系统内置' : '自定义' }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column label="状态" width="90">
                <template #default="{ row }">
                  <el-tag :type="row.isEnabled === BackendRoleStatus.Enabled ? 'success' : 'info'" size="small">
                    {{ labelOf(BackendRoleStatusLabels, row.isEnabled) }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column label="更新时间" width="170">
                <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
              </el-table-column>
              <el-table-column label="操作" width="240" fixed="right">
                <template #default="{ row }">
                  <el-button link type="primary" @click="openEditRole(row)">编辑</el-button>
                  <el-button link type="primary" @click="openRolePermissions(row)">分配权限</el-button>
                  <el-button
                    link
                    :type="row.isEnabled === BackendRoleStatus.Enabled ? 'warning' : 'success'"
                    @click="toggleRoleStatus(row)"
                  >
                    {{ row.isEnabled === BackendRoleStatus.Enabled ? '禁用' : '启用' }}
                  </el-button>
                </template>
              </el-table-column>
            </el-table>
          </el-tab-pane>

          <!-- 权限管理 -->
          <el-tab-pane label="权限管理" name="permissions">
            <div class="toolbar">
              <el-button type="primary" @click="openCreatePermission">新建权限</el-button>
              <el-button :loading="permissionsLoading" @click="loadPermissions">刷新</el-button>
            </div>
            <el-table v-loading="permissionsLoading" :data="permissions" border>
              <el-table-column prop="permissionCode" label="权限编码" width="200" />
              <el-table-column prop="permissionName" label="权限名称" width="150" />
              <el-table-column prop="moduleCode" label="模块编码" width="140" />
              <el-table-column label="说明" min-width="180" show-overflow-tooltip>
                <template #default="{ row }">{{ row.description ?? '-' }}</template>
              </el-table-column>
              <el-table-column label="状态" width="90">
                <template #default="{ row }">
                  <el-tag :type="row.isEnabled ? 'success' : 'info'" size="small">
                    {{ row.isEnabled ? '启用' : '禁用' }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column label="创建时间" width="170">
                <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
              </el-table-column>
              <el-table-column label="操作" width="160" fixed="right">
                <template #default="{ row }">
                  <el-button link type="primary" @click="openEditPermission(row)">编辑</el-button>
                  <el-button
                    link
                    :type="row.isEnabled ? 'warning' : 'success'"
                    @click="togglePermissionStatus(row)"
                  >
                    {{ row.isEnabled ? '禁用' : '启用' }}
                  </el-button>
                </template>
              </el-table-column>
            </el-table>
          </el-tab-pane>

          <!-- 用户角色 -->
          <el-tab-pane label="用户角色" name="user-roles">
            <el-form :inline="true" @submit.prevent>
              <el-form-item label="用户 ID">
                <el-input-number v-model="userIdInput" :min="1" :step="1" :precision="0" />
              </el-form-item>
              <el-form-item>
                <el-button type="primary" :loading="userRolesLoading" @click="queryUserRoles">
                  查询
                </el-button>
              </el-form-item>
            </el-form>

            <template v-if="queriedUserId !== null">
              <div class="toolbar">
                <span class="muted">用户 {{ queriedUserId }} 的后台角色</span>
                <span class="toolbar-spacer" />
                <el-select v-model="assignRoleId" placeholder="选择要分配的角色" style="width: 220px">
                  <el-option
                    v-for="role in roles"
                    :key="role.id"
                    :label="`${role.roleName}（${role.roleCode}）`"
                    :value="role.id"
                  />
                </el-select>
                <el-button type="primary" :loading="assigning" @click="assignUserRole">
                  分配角色
                </el-button>
              </div>

              <el-table v-loading="userRolesLoading" :data="userRoles" border>
                <el-table-column prop="roleCode" label="角色编码" width="180" />
                <el-table-column prop="roleName" label="角色名称" width="160" />
                <el-table-column label="角色状态" width="100">
                  <template #default="{ row }">
                    <el-tag
                      :type="row.roleStatus === BackendRoleStatus.Enabled ? 'success' : 'info'"
                      size="small"
                    >
                      {{ labelOf(BackendRoleStatusLabels, row.roleStatus) }}
                    </el-tag>
                  </template>
                </el-table-column>
                <el-table-column label="分配时间" width="170">
                  <template #default="{ row }">{{ formatDateTime(row.assignedAt) }}</template>
                </el-table-column>
                <el-table-column label="操作" width="100" fixed="right">
                  <template #default="{ row }">
                    <el-button link type="danger" @click="revokeUserRole(row)">撤销</el-button>
                  </template>
                </el-table-column>
              </el-table>

              <div v-if="!userRolesLoading && userRoles.length === 0" class="empty-tip">
                该用户尚未分配后台角色
              </div>
            </template>
            <div v-else class="empty-tip">输入用户 ID 后查询其后台角色</div>
          </el-tab-pane>
        </el-tabs>
      </template>
    </div>

    <!-- 新建/编辑角色 -->
    <el-dialog
      v-model="roleDialogVisible"
      :title="roleDialogMode === 'create' ? '新建后台角色' : '编辑后台角色'"
      width="480px"
    >
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="角色编码" required>
          <el-input
            v-model="roleForm.roleCode"
            :disabled="roleDialogMode === 'edit'"
            placeholder="大写字母、数字、下划线，如 OPS_VIEWER"
          />
        </el-form-item>
        <el-form-item label="角色名称" required>
          <el-input v-model="roleForm.roleName" placeholder="如 运营查看员" />
        </el-form-item>
        <el-form-item label="说明">
          <el-input v-model="roleForm.description" type="textarea" :rows="2" maxlength="200" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="roleDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="savingRole" @click="saveRole">保存</el-button>
      </template>
    </el-dialog>

    <!-- 角色权限分配 -->
    <el-dialog
      v-model="permDialogVisible"
      :title="`分配权限 - ${permDialogRole?.roleName ?? ''}`"
      width="820px"
    >
      <el-table v-loading="rolePermLoading" :data="allPermissions" border max-height="420">
        <el-table-column prop="permissionCode" label="权限编码" width="190" />
        <el-table-column prop="permissionName" label="权限名称" width="140" />
        <el-table-column prop="moduleCode" label="模块编码" width="120" />
        <el-table-column label="权限状态" width="90">
          <template #default="{ row }">
            <el-tag :type="row.isEnabled ? 'success' : 'info'" size="small">
              {{ row.isEnabled ? '启用' : '禁用' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="分配状态" width="90">
          <template #default="{ row }">
            <el-tag
              :type="isAssigned(row.id) ? 'success' : 'info'"
              size="small"
            >
              {{ isAssigned(row.id) ? '已分配' : '未分配' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="100" fixed="right">
          <template #default="{ row }">
            <el-button
              v-if="!isAssigned(row.id)"
              link
              type="primary"
              @click="assignPermission(row)"
            >
              分配
            </el-button>
            <el-button v-else link type="danger" @click="revokePermission(row)">撤销</el-button>
          </template>
        </el-table-column>
      </el-table>
      <template #footer>
        <el-button @click="permDialogVisible = false">关闭</el-button>
      </template>
    </el-dialog>

    <!-- 新建/编辑权限 -->
    <el-dialog
      v-model="permissionDialogVisible"
      :title="permissionDialogMode === 'create' ? '新建权限' : '编辑权限'"
      width="480px"
    >
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="权限编码" required>
          <el-input
            v-model="permissionForm.permissionCode"
            :disabled="permissionDialogMode === 'edit'"
            placeholder="大写字母、数字、下划线，如 REPORT_VIEW"
          />
        </el-form-item>
        <el-form-item label="权限名称" required>
          <el-input v-model="permissionForm.permissionName" placeholder="如 报表查看" />
        </el-form-item>
        <el-form-item label="模块编码" required>
          <el-input
            v-model="permissionForm.moduleCode"
            :disabled="permissionDialogMode === 'edit'"
            placeholder="如 REPORT"
          />
        </el-form-item>
        <el-form-item label="说明">
          <el-input v-model="permissionForm.description" type="textarea" :rows="2" maxlength="200" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="permissionDialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="savingPermission" @click="savePermission">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import {
  assignRolePermissionApi,
  assignUserRoleApi,
  createPermissionApi,
  createRoleApi,
  getPermissionsApi,
  getRolePermissionsApi,
  getRolesApi,
  getUserRolesApi,
  revokeRolePermissionApi,
  revokeUserRoleApi,
  updatePermissionApi,
  updatePermissionStatusApi,
  updateRoleApi,
  updateRoleStatusApi
} from '@/api'
import { useAuthStore } from '@/stores/auth'
import { BackendRoleStatus, BackendRoleStatusLabels, PermissionCodes, labelOf } from '@/types/enums'
import type { PermissionDto, RoleDto, RolePermissionDto, UserRoleDto } from '@/types/models'
import { formatDateTime } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.RbacManage))
const activeTab = ref('roles')

// ===== 角色 =====
const roles = ref<RoleDto[]>([])
const rolesLoading = ref(false)
const roleDialogVisible = ref(false)
const roleDialogMode = ref<'create' | 'edit'>('create')
const editingRole = ref<RoleDto | null>(null)
const savingRole = ref(false)
const roleForm = reactive({
  roleCode: '',
  roleName: '',
  description: ''
})

// ===== 角色权限分配 =====
const permDialogVisible = ref(false)
const permDialogRole = ref<RoleDto | null>(null)
const allPermissions = ref<PermissionDto[]>([])
const assignedPermissions = ref<RolePermissionDto[]>([])
const rolePermLoading = ref(false)

// ===== 权限 =====
const permissions = ref<PermissionDto[]>([])
const permissionsLoading = ref(false)
const permissionDialogVisible = ref(false)
const permissionDialogMode = ref<'create' | 'edit'>('create')
const editingPermission = ref<PermissionDto | null>(null)
const savingPermission = ref(false)
const permissionForm = reactive({
  permissionCode: '',
  permissionName: '',
  moduleCode: '',
  description: ''
})

// ===== 用户角色 =====
const userIdInput = ref<number | null>(null)
const queriedUserId = ref<number | null>(null)
const userRoles = ref<UserRoleDto[]>([])
const userRolesLoading = ref(false)
const assignRoleId = ref<number | null>(null)
const assigning = ref(false)

onMounted(async () => {
  await auth.loadPermissions()
  if (allowed.value) {
    await Promise.all([loadRoles(), loadPermissions()])
  }
})

async function loadRoles(): Promise<void> {
  rolesLoading.value = true
  try {
    roles.value = await getRolesApi()
  } catch {
    roles.value = []
  } finally {
    rolesLoading.value = false
  }
}

async function loadPermissions(): Promise<void> {
  permissionsLoading.value = true
  try {
    permissions.value = await getPermissionsApi()
  } catch {
    permissions.value = []
  } finally {
    permissionsLoading.value = false
  }
}

// ===== 角色操作 =====

function openCreateRole(): void {
  roleDialogMode.value = 'create'
  editingRole.value = null
  roleForm.roleCode = ''
  roleForm.roleName = ''
  roleForm.description = ''
  roleDialogVisible.value = true
}

function openEditRole(row: RoleDto): void {
  roleDialogMode.value = 'edit'
  editingRole.value = row
  roleForm.roleCode = row.roleCode
  roleForm.roleName = row.roleName
  roleForm.description = row.description ?? ''
  roleDialogVisible.value = true
}

async function saveRole(): Promise<void> {
  const roleCode = roleForm.roleCode.trim()
  const roleName = roleForm.roleName.trim()
  if (roleDialogMode.value === 'create' && !roleCode) {
    ElMessage.warning('请输入角色编码')
    return
  }
  if (!roleName) {
    ElMessage.warning('请输入角色名称')
    return
  }
  savingRole.value = true
  try {
    const description = roleForm.description.trim() || null
    if (roleDialogMode.value === 'create') {
      await createRoleApi({ roleCode, roleName, description })
      ElMessage.success('角色已创建')
    } else if (editingRole.value) {
      await updateRoleApi(editingRole.value.id, {
        roleName,
        description,
        rowVersion: editingRole.value.rowVersion
      })
      ElMessage.success('角色已更新')
    }
    roleDialogVisible.value = false
    await loadRoles()
  } catch {
    // 已统一提示。
  } finally {
    savingRole.value = false
  }
}

async function toggleRoleStatus(row: RoleDto): Promise<void> {
  const target =
    row.isEnabled === BackendRoleStatus.Enabled
      ? BackendRoleStatus.Disabled
      : BackendRoleStatus.Enabled
  const actionLabel = target === BackendRoleStatus.Enabled ? '启用' : '禁用'
  try {
    await ElMessageBox.confirm(`确认${actionLabel}角色「${row.roleName}」吗？`, `角色${actionLabel}`, {
      type: 'warning'
    })
  } catch {
    return
  }
  try {
    await updateRoleStatusApi(row.id, { status: target, rowVersion: row.rowVersion })
    ElMessage.success(`角色已${actionLabel}`)
    await loadRoles()
  } catch {
    // 已统一提示。
  }
}

// ===== 角色权限分配 =====

async function openRolePermissions(row: RoleDto): Promise<void> {
  permDialogRole.value = row
  permDialogVisible.value = true
  await Promise.all([loadAllPermissions(), loadAssignedPermissions()])
}

async function loadAllPermissions(): Promise<void> {
  rolePermLoading.value = true
  try {
    allPermissions.value = await getPermissionsApi()
  } catch {
    allPermissions.value = []
  } finally {
    rolePermLoading.value = false
  }
}

async function loadAssignedPermissions(): Promise<void> {
  const role = permDialogRole.value
  if (!role) {
    return
  }
  try {
    assignedPermissions.value = await getRolePermissionsApi(role.id)
  } catch {
    assignedPermissions.value = []
  }
}

function isAssigned(permissionId: number): boolean {
  return assignedPermissions.value.some((item) => item.permissionId === permissionId)
}

async function assignPermission(permission: PermissionDto): Promise<void> {
  const role = permDialogRole.value
  if (!role) {
    return
  }
  try {
    await assignRolePermissionApi(role.id, permission.id)
    ElMessage.success('权限已分配')
    await loadAssignedPermissions()
  } catch {
    // 已统一提示。
  }
}

async function revokePermission(permission: PermissionDto): Promise<void> {
  const role = permDialogRole.value
  if (!role) {
    return
  }
  try {
    await ElMessageBox.confirm(
      `确认撤销角色「${role.roleName}」的权限「${permission.permissionName}」吗？`,
      '撤销权限',
      { type: 'warning' }
    )
  } catch {
    return
  }
  try {
    await revokeRolePermissionApi(role.id, permission.id)
    ElMessage.success('权限已撤销')
    await loadAssignedPermissions()
  } catch {
    // 已统一提示。
  }
}

// ===== 权限操作 =====

function openCreatePermission(): void {
  permissionDialogMode.value = 'create'
  editingPermission.value = null
  permissionForm.permissionCode = ''
  permissionForm.permissionName = ''
  permissionForm.moduleCode = ''
  permissionForm.description = ''
  permissionDialogVisible.value = true
}

function openEditPermission(row: PermissionDto): void {
  permissionDialogMode.value = 'edit'
  editingPermission.value = row
  permissionForm.permissionCode = row.permissionCode
  permissionForm.permissionName = row.permissionName
  permissionForm.moduleCode = row.moduleCode
  permissionForm.description = row.description ?? ''
  permissionDialogVisible.value = true
}

async function savePermission(): Promise<void> {
  const permissionCode = permissionForm.permissionCode.trim()
  const permissionName = permissionForm.permissionName.trim()
  const moduleCode = permissionForm.moduleCode.trim()
  if (permissionDialogMode.value === 'create' && !permissionCode) {
    ElMessage.warning('请输入权限编码')
    return
  }
  if (!permissionName) {
    ElMessage.warning('请输入权限名称')
    return
  }
  if (permissionDialogMode.value === 'create' && !moduleCode) {
    ElMessage.warning('请输入模块编码')
    return
  }
  savingPermission.value = true
  try {
    const description = permissionForm.description.trim() || null
    if (permissionDialogMode.value === 'create') {
      await createPermissionApi({ permissionCode, permissionName, moduleCode, description })
      ElMessage.success('权限已创建')
    } else if (editingPermission.value) {
      await updatePermissionApi(editingPermission.value.id, { permissionName, description })
      ElMessage.success('权限已更新')
    }
    permissionDialogVisible.value = false
    await loadPermissions()
  } catch {
    // 已统一提示。
  } finally {
    savingPermission.value = false
  }
}

async function togglePermissionStatus(row: PermissionDto): Promise<void> {
  const targetEnabled = !row.isEnabled
  const actionLabel = targetEnabled ? '启用' : '禁用'
  try {
    await ElMessageBox.confirm(
      `确认${actionLabel}权限「${row.permissionName}」吗？`,
      `权限${actionLabel}`,
      { type: 'warning' }
    )
  } catch {
    return
  }
  try {
    await updatePermissionStatusApi(row.id, targetEnabled)
    ElMessage.success(`权限已${actionLabel}`)
    await loadPermissions()
  } catch {
    // 已统一提示。
  }
}

// ===== 用户角色 =====

async function queryUserRoles(): Promise<void> {
  const userId = userIdInput.value
  if (!userId || userId < 1) {
    ElMessage.warning('请输入有效的用户 ID')
    return
  }
  queriedUserId.value = userId
  assignRoleId.value = null
  await loadUserRoles()
}

async function loadUserRoles(): Promise<void> {
  const userId = queriedUserId.value
  if (userId === null) {
    return
  }
  userRolesLoading.value = true
  try {
    userRoles.value = await getUserRolesApi(userId)
  } catch {
    userRoles.value = []
  } finally {
    userRolesLoading.value = false
  }
}

async function assignUserRole(): Promise<void> {
  const userId = queriedUserId.value
  const roleId = assignRoleId.value
  if (userId === null) {
    return
  }
  if (!roleId) {
    ElMessage.warning('请选择要分配的角色')
    return
  }
  assigning.value = true
  try {
    await assignUserRoleApi(userId, roleId)
    ElMessage.success('角色已分配')
    assignRoleId.value = null
    await loadUserRoles()
  } catch {
    // 已统一提示。
  } finally {
    assigning.value = false
  }
}

async function revokeUserRole(row: UserRoleDto): Promise<void> {
  try {
    await ElMessageBox.confirm(
      `确认撤销用户 ${row.userId} 的角色「${row.roleName}」吗？`,
      '撤销用户角色',
      { type: 'warning' }
    )
  } catch {
    return
  }
  try {
    await revokeUserRoleApi(row.userId, row.roleId)
    ElMessage.success('用户角色已撤销')
    await loadUserRoles()
  } catch {
    // 已统一提示。
  }
}
</script>
