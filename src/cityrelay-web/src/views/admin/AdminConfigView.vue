<template>
  <div class="page-container">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有系统配置管理权限（需要 SYSTEM_CONFIG_MANAGE）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <template v-else>
        <div class="page-header">
          <h3>系统配置</h3>
          <el-button type="primary" @click="openCreate">新建配置</el-button>
        </div>

        <el-form :inline="true" @submit.prevent>
          <el-form-item label="配置分组">
            <el-input v-model="filters.configGroup" placeholder="如 FREIGHT" clearable style="width: 150px" />
          </el-form-item>
          <el-form-item label="关键字">
            <el-input v-model="filters.keyword" placeholder="配置键或说明" clearable style="width: 180px" />
          </el-form-item>
          <el-form-item label="状态">
            <el-select v-model="filters.isEnabled" placeholder="全部" clearable style="width: 120px">
              <el-option label="启用" :value="true" />
              <el-option label="禁用" :value="false" />
            </el-select>
          </el-form-item>
          <el-form-item>
            <el-button type="primary" :loading="loading" @click="search">查询</el-button>
            <el-button @click="resetFilters">重置</el-button>
          </el-form-item>
        </el-form>

        <el-table v-loading="loading" :data="items" border>
          <el-table-column prop="configKey" label="配置键" width="200" />
          <el-table-column label="配置值" min-width="160" show-overflow-tooltip>
            <template #default="{ row }">{{ row.configValue ?? '-' }}</template>
          </el-table-column>
          <el-table-column prop="configGroup" label="配置分组" width="130" />
          <el-table-column label="说明" min-width="180" show-overflow-tooltip>
            <template #default="{ row }">{{ row.configDescription ?? '-' }}</template>
          </el-table-column>
          <el-table-column label="状态" width="90">
            <template #default="{ row }">
              <el-tag :type="row.isEnabled ? 'success' : 'info'" size="small">
                {{ row.isEnabled ? '启用' : '禁用' }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="更新时间" width="170">
            <template #default="{ row }">{{ formatDateTime(row.updatedAt) }}</template>
          </el-table-column>
          <el-table-column label="操作" width="90" fixed="right">
            <template #default="{ row }">
              <el-button link type="primary" @click="openEdit(row)">编辑</el-button>
            </template>
          </el-table-column>
        </el-table>

        <div class="pagination-bar">
          <el-pagination
            v-model:current-page="pageNumber"
            v-model:page-size="pageSize"
            :total="total"
            :page-sizes="[10, 20, 50]"
            layout="total, sizes, prev, pager, next"
            @current-change="load"
            @size-change="onSizeChange"
          />
        </div>
      </template>
    </div>

    <el-dialog
      v-model="dialogVisible"
      :title="dialogMode === 'create' ? '新建系统配置' : '编辑系统配置'"
      width="520px"
    >
      <el-form label-width="90px" @submit.prevent>
        <el-form-item label="配置键" required>
          <el-input
            v-model="form.configKey"
            :disabled="dialogMode === 'edit'"
            placeholder="大写字母、数字、下划线，如 FREIGHT_MAX_DAYS"
          />
        </el-form-item>
        <el-form-item label="配置值">
          <el-input v-model="form.configValue" type="textarea" :rows="2" placeholder="仅填写非秘密内容" />
        </el-form-item>
        <el-form-item label="配置分组" required>
          <el-input v-model="form.configGroup" placeholder="如 FREIGHT" />
        </el-form-item>
        <el-form-item label="说明">
          <el-input v-model="form.configDescription" type="textarea" :rows="2" maxlength="200" />
        </el-form-item>
        <el-form-item label="是否启用">
          <el-switch v-model="form.isEnabled" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { createSystemConfigApi, getSystemConfigsApi, updateSystemConfigApi } from '@/api'
import { useAuthStore } from '@/stores/auth'
import { PermissionCodes } from '@/types/enums'
import type { SystemConfigurationDto } from '@/types/models'
import { formatDateTime } from '@/utils/format'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.SystemConfigManage))

const loading = ref(false)
const items = ref<SystemConfigurationDto[]>([])
const pageNumber = ref(1)
const pageSize = ref(20)
const total = ref(0)

const filters = reactive({
  configGroup: '',
  keyword: '',
  isEnabled: null as boolean | null
})

const dialogVisible = ref(false)
const dialogMode = ref<'create' | 'edit'>('create')
const editing = ref<SystemConfigurationDto | null>(null)
const saving = ref(false)
const form = reactive({
  configKey: '',
  configValue: '',
  configGroup: '',
  configDescription: '',
  isEnabled: true
})

onMounted(async () => {
  await auth.loadPermissions()
  if (allowed.value) {
    await load()
  }
})

async function load(): Promise<void> {
  loading.value = true
  try {
    const result = await getSystemConfigsApi({
      configGroup: filters.configGroup.trim(),
      keyword: filters.keyword.trim(),
      isEnabled: filters.isEnabled,
      pageNumber: pageNumber.value,
      pageSize: pageSize.value
    })
    items.value = result.items
    total.value = result.totalCount
    if (items.value.length === 0 && pageNumber.value > 1) {
      pageNumber.value -= 1
      await load()
    }
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
}

function search(): void {
  pageNumber.value = 1
  void load()
}

function resetFilters(): void {
  filters.configGroup = ''
  filters.keyword = ''
  filters.isEnabled = null
  pageNumber.value = 1
  void load()
}

function onSizeChange(): void {
  pageNumber.value = 1
  void load()
}

function openCreate(): void {
  dialogMode.value = 'create'
  editing.value = null
  form.configKey = ''
  form.configValue = ''
  form.configGroup = ''
  form.configDescription = ''
  form.isEnabled = true
  dialogVisible.value = true
}

function openEdit(row: SystemConfigurationDto): void {
  dialogMode.value = 'edit'
  editing.value = row
  form.configKey = row.configKey
  form.configValue = row.configValue ?? ''
  form.configGroup = row.configGroup
  form.configDescription = row.configDescription ?? ''
  form.isEnabled = row.isEnabled
  dialogVisible.value = true
}

async function save(): Promise<void> {
  const configKey = form.configKey.trim()
  const configGroup = form.configGroup.trim()
  if (dialogMode.value === 'create' && !configKey) {
    ElMessage.warning('请输入配置键')
    return
  }
  if (!configGroup) {
    ElMessage.warning('请输入配置分组')
    return
  }
  saving.value = true
  try {
    const configValue = form.configValue.trim() || null
    const configDescription = form.configDescription.trim() || null
    if (dialogMode.value === 'create') {
      await createSystemConfigApi({
        configKey,
        configValue,
        configGroup,
        configDescription,
        isEnabled: form.isEnabled
      })
      ElMessage.success('配置已创建')
    } else if (editing.value) {
      await updateSystemConfigApi(editing.value.id, {
        rowVersion: editing.value.rowVersion,
        configValue,
        configGroup,
        configDescription,
        isEnabled: form.isEnabled
      })
      ElMessage.success('配置已更新')
    }
    dialogVisible.value = false
    await load()
  } catch {
    // 已统一提示。
  } finally {
    saving.value = false
  }
}
</script>
